import threading
import time
from collections.abc import Callable
from dataclasses import dataclass
from enum import StrEnum

MILLISECONDS_PER_SECOND = 1000
UNFINISHED_SECONDS = 2.0


class FrameOutcome(StrEnum):
    DELIVERED = "delivered"
    DROPPED = "dropped"
    LATE = "late"
    SKIPPED = "skipped"
    UNFINISHED = "unfinished"


@dataclass(frozen=True, slots=True)
class FrameRow:
    arrived_at: float
    pts: int
    decode_ms: float | None
    transfer_ms: float | None
    color_ms: float | None
    deliver_ms: float | None
    finished_at: float
    outcome: FrameOutcome

    @property
    def agent_ms(self) -> float | None:
        if self.outcome is not FrameOutcome.DELIVERED:
            return None
        return (self.finished_at - self.arrived_at) * MILLISECONDS_PER_SECOND


@dataclass(slots=True)
class OpenFrame:
    arrived_at: float
    decode_ms: float | None = None
    transfer_ms: float | None = None
    color_ms: float | None = None


class FrameTrace:
    def __init__(self, clock: Callable[[], float] = time.monotonic) -> None:
        self.enabled = False
        self._clock = clock
        self._lock = threading.Lock()
        self._open: dict[int, OpenFrame] = {}
        self._finished: list[FrameRow] = []

    def arrived(self, pts: int) -> None:
        if not self.enabled:
            return
        with self._lock:
            self._open[pts] = OpenFrame(self._clock())

    def decoded(self, pts: int | None, decode_ms: float, transfer_ms: float) -> None:
        if not self.enabled or pts is None:
            return
        with self._lock:
            frame = self._open.get(pts)
            if frame is not None:
                frame.decode_ms, frame.transfer_ms = decode_ms, transfer_ms

    def colored(self, pts: int | None, milliseconds: float) -> None:
        if not self.enabled or pts is None:
            return
        with self._lock:
            frame = self._open.get(pts)
            if frame is not None:
                frame.color_ms = milliseconds

    def delivered(self, pts: int | None, deliver_ms: float | None, *, shown: bool) -> None:
        outcome = FrameOutcome.DELIVERED if shown else FrameOutcome.SKIPPED
        self._finish(pts, outcome, deliver_ms)

    def dropped(self, pts: int | None) -> None:
        self._finish(pts, FrameOutcome.DROPPED)

    def late(self, pts: int | None) -> None:
        self._finish(pts, FrameOutcome.LATE)

    def skipped(self, pts: int | None) -> None:
        self._finish(pts, FrameOutcome.SKIPPED)

    def take(self) -> list[FrameRow]:
        now = self._clock()
        with self._lock:
            for pts in [pts for pts, frame in self._open.items() if now - frame.arrived_at > UNFINISHED_SECONDS]:
                self._close(pts, self._open.pop(pts), FrameOutcome.UNFINISHED, None, now)
            rows, self._finished = self._finished, []
        return sorted(rows, key=lambda row: row.arrived_at)

    def clear(self) -> None:
        with self._lock:
            self._open.clear()
            self._finished.clear()

    def _finish(self, pts: int | None, outcome: FrameOutcome, deliver_ms: float | None = None) -> None:
        if not self.enabled or pts is None:
            return
        now = self._clock()
        with self._lock:
            frame = self._open.pop(pts, None)
            if frame is not None:
                self._close(pts, frame, outcome, deliver_ms, now)

    def _close(self, pts: int, frame: OpenFrame, outcome: FrameOutcome, deliver_ms: float | None, now: float) -> None:
        self._finished.append(
            FrameRow(
                arrived_at=frame.arrived_at,
                pts=pts,
                decode_ms=frame.decode_ms,
                transfer_ms=frame.transfer_ms,
                color_ms=frame.color_ms,
                deliver_ms=deliver_ms,
                finished_at=now,
                outcome=outcome,
            )
        )
