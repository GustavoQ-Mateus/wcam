import statistics
from collections.abc import Iterable, Sequence
from dataclasses import dataclass, field
from enum import StrEnum

from wcam.diagnostics.frame_trace import FrameOutcome, FrameRow

MILLISECONDS_PER_SECOND = 1000
DIP_GAP_FACTOR = 2.5
DIP_FPS_RATIO = 0.8
DIP_MERGE_SECONDS = 2.0
DIP_WARMUP_SECONDS = 2.0
LOOP_LAG_LIMIT_MS = 50.0
P95 = 0.95
QUIET_LIMITATION = "none"


class DipCause(StrEnum):
    PHONE = "phone"
    NETWORK = "network"
    AGENT_LOOP = "agent_loop"
    DECODE = "decode"
    TRANSFER = "transfer"
    COLOR = "color"
    DELIVER = "deliver"
    UNKNOWN = "unknown"


@dataclass(frozen=True, slots=True)
class SecondSample:
    at: float
    target_fps: float
    delivered_fps: float
    rows: Sequence[FrameRow] = ()
    phone_fps: float | None = None
    quality_limitation: str | None = None
    lost: int = 0
    stalls: int = 0
    keyframe_requests: int = 0
    loop_lag_ms: float = 0.0


@dataclass(frozen=True, slots=True)
class StageTimes:
    decode: float | None
    transfer: float | None
    color: float | None
    deliver: float | None


@dataclass(frozen=True, slots=True)
class Dip:
    started: float
    ended: float
    worst_gap_ms: float
    min_fps: float
    cause: DipCause
    stages: StageTimes

    @property
    def duration_ms(self) -> float:
        return (self.ended - self.started) * MILLISECONDS_PER_SECOND


@dataclass(slots=True)
class OpenDip:
    started: float
    ended: float
    last_trigger: float
    worst_gap_ms: float
    samples: list[SecondSample] = field(default_factory=list[SecondSample])
    arrival_gap_ms: float = 0.0


@dataclass(frozen=True, slots=True)
class Gap:
    started: float
    ended: float

    @property
    def milliseconds(self) -> float:
        return (self.ended - self.started) * MILLISECONDS_PER_SECOND


class DipDetector:
    def __init__(self) -> None:
        self._watching_since: float | None = None
        self._last_delivered: float | None = None
        self._last_arrived: float | None = None
        self._open: OpenDip | None = None

    def observe(self, sample: SecondSample) -> Dip | None:
        if self._watching_since is None:
            self._watching_since = sample.at
        delivered_gap = self._worst_gap(sample, delivered=True)
        arrival_gap = self._worst_gap(sample, delivered=False)
        if self._triggered(sample, delivered_gap):
            self._extend(sample, delivered_gap, arrival_gap)
            return None
        if self._open is not None:
            self._open.samples.append(sample)
            if sample.at - self._open.last_trigger >= DIP_MERGE_SECONDS:
                return self._close(self._open)
        return None

    def stop(self) -> Dip | None:
        dip = self._close(self._open) if self._open is not None else None
        self._watching_since = self._last_delivered = self._last_arrived = None
        return dip

    def _triggered(self, sample: SecondSample, gap: Gap | None) -> bool:
        if self._watching_since is None or sample.at - self._watching_since < DIP_WARMUP_SECONDS:
            return False
        gap_limit_ms = DIP_GAP_FACTOR * MILLISECONDS_PER_SECOND / sample.target_fps
        slow = sample.delivered_fps < DIP_FPS_RATIO * sample.target_fps
        return slow or (gap is not None and gap.milliseconds > gap_limit_ms)

    def _extend(self, sample: SecondSample, delivered_gap: Gap | None, arrival_gap: Gap | None) -> None:
        started = sample.at - 1 if delivered_gap is None else min(delivered_gap.started, sample.at - 1)
        ended = sample.at if delivered_gap is None else delivered_gap.ended
        gap_ms = 0.0 if delivered_gap is None else delivered_gap.milliseconds
        arrival_ms = 0.0 if arrival_gap is None else arrival_gap.milliseconds
        if self._open is None:
            self._open = OpenDip(started, ended, sample.at, gap_ms, [sample], arrival_ms)
            return
        dip = self._open
        dip.ended = max(dip.ended, ended)
        dip.last_trigger = sample.at
        dip.worst_gap_ms = max(dip.worst_gap_ms, gap_ms)
        dip.arrival_gap_ms = max(dip.arrival_gap_ms, arrival_ms)
        dip.samples.append(sample)

    def _close(self, dip: OpenDip) -> Dip:
        self._open = None
        triggered = [sample for sample in dip.samples if sample.at <= dip.last_trigger]
        rows = [row for sample in dip.samples for row in sample.rows]
        return Dip(
            started=dip.started,
            ended=dip.ended,
            worst_gap_ms=round(dip.worst_gap_ms, 1),
            min_fps=min(sample.delivered_fps for sample in triggered),
            cause=dip_cause(triggered, rows, dip.arrival_gap_ms),
            stages=stage_p95(rows),
        )

    def _worst_gap(self, sample: SecondSample, *, delivered: bool) -> Gap | None:
        times = [row_time(row, delivered=delivered) for row in sample.rows if counts(row, delivered=delivered)]
        previous = self._last_delivered if delivered else self._last_arrived
        worst: Gap | None = None
        for moment in sorted(times):
            if previous is not None and (worst is None or moment - previous > worst.ended - worst.started):
                worst = Gap(previous, moment)
            previous = moment
        if delivered:
            self._last_delivered = previous
        else:
            self._last_arrived = previous
        return worst


def counts(row: FrameRow, *, delivered: bool) -> bool:
    return not delivered or row.outcome is FrameOutcome.DELIVERED


def row_time(row: FrameRow, *, delivered: bool) -> float:
    return row.finished_at if delivered else row.arrived_at


def dip_cause(samples: Sequence[SecondSample], rows: Sequence[FrameRow], arrival_gap_ms: float) -> DipCause:
    budget_ms = MILLISECONDS_PER_SECOND / samples[0].target_fps
    loop_lagged = any(sample.loop_lag_ms > LOOP_LAG_LIMIT_MS for sample in samples)
    if any(phone_slowed(sample) for sample in samples):
        return DipCause.PHONE
    if any(sample.lost or sample.stalls or sample.keyframe_requests for sample in samples):
        return DipCause.NETWORK
    if arrival_gap_ms > DIP_GAP_FACTOR * budget_ms and not loop_lagged:
        return DipCause.NETWORK
    if loop_lagged:
        return DipCause.AGENT_LOOP
    return slowest_stage(rows, budget_ms)


def phone_slowed(sample: SecondSample) -> bool:
    limited = sample.quality_limitation not in (None, QUIET_LIMITATION)
    slow = sample.phone_fps is not None and sample.phone_fps < DIP_FPS_RATIO * sample.target_fps
    return limited or slow


def slowest_stage(rows: Sequence[FrameRow], budget_ms: float) -> DipCause:
    worst = {
        DipCause.DECODE: highest(row.decode_ms for row in rows),
        DipCause.TRANSFER: highest(row.transfer_ms for row in rows),
        DipCause.COLOR: highest(row.color_ms for row in rows),
        DipCause.DELIVER: highest(row.deliver_ms for row in rows),
    }
    cause, milliseconds = max(worst.items(), key=lambda item: item[1])
    return cause if milliseconds > budget_ms else DipCause.UNKNOWN


def highest(values: Iterable[float | None]) -> float:
    return max((value for value in values if value is not None), default=0.0)


def stage_p95(rows: Sequence[FrameRow]) -> StageTimes:
    return StageTimes(
        decode=p95([row.decode_ms for row in rows]),
        transfer=p95([row.transfer_ms for row in rows]),
        color=p95([row.color_ms for row in rows]),
        deliver=p95([row.deliver_ms for row in rows]),
    )


def p95(values: list[float | None]) -> float | None:
    present = sorted(value for value in values if value is not None)
    if not present:
        return None
    if len(present) == 1:
        return round(present[0], 2)
    return round(statistics.quantiles(present, n=100, method="inclusive")[int(P95 * 100) - 1], 2)
