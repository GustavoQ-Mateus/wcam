import asyncio
import logging
import math
import time
from collections.abc import Callable, Mapping
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timedelta
from typing import cast

from wcam.clock import Clock, utc_now
from wcam.diagnostics.dev_console import DevConsole, iso_milliseconds
from wcam.diagnostics.dev_events import DevEventLog
from wcam.diagnostics.dev_log_files import CsvValue, DevLog, DevLogFiles
from wcam.diagnostics.dips import Dip, DipDetector, SecondSample
from wcam.diagnostics.frame_trace import FrameRow
from wcam.media.metrics import ReceiveStats
from wcam.media.pipeline import FramePipeline, FrameSource

TICK_SECONDS = 1.0
LOOP_LAG_SAMPLE_SECONDS = 0.1
PRUNE_SECONDS = 60.0
MILLISECONDS_PER_SECOND = 1000
DIP_EVENT = "dip"
WRITER_NAME = "wcam-dev-log"
WATCHED_SOURCES = (FrameSource.PHONE, FrameSource.VIDEO)

type Json = Mapping[str, object]

logger = logging.getLogger(__name__)


class LoopLag:
    def __init__(self) -> None:
        self._worst_ms = 0.0

    async def run(self) -> None:
        loop = asyncio.get_running_loop()
        while True:
            expected = loop.time() + LOOP_LAG_SAMPLE_SECONDS
            await asyncio.sleep(LOOP_LAG_SAMPLE_SECONDS)
            self._worst_ms = max(self._worst_ms, (loop.time() - expected) * MILLISECONDS_PER_SECOND)

    def take(self) -> float:
        worst, self._worst_ms = self._worst_ms, 0.0
        return round(worst, 1)


class DevRecorder:
    def __init__(
        self,
        files: DevLogFiles,
        pipeline: FramePipeline,
        console: DevConsole,
        events: DevEventLog,
        system_cpu_percent: Callable[[], float],
        clock: Callable[[], float] = time.monotonic,
        wall_clock: Clock = utc_now,
    ) -> None:
        self._files = files
        self._pipeline = pipeline
        self._console = console
        self._events = events
        self._system_cpu_percent = system_cpu_percent
        self._clock = clock
        self._wall_clock = wall_clock
        self._origin = clock()
        self._loop_lag = LoopLag()
        self._detector = DipDetector()
        self._previous_link: ReceiveStats | None = None
        self._writer = ThreadPoolExecutor(max_workers=1, thread_name_prefix=WRITER_NAME)
        self._pruned_at: float | None = None
        pipeline.frame_trace.enabled = True

    async def run(self) -> None:
        try:
            async with asyncio.TaskGroup() as group:
                group.create_task(self._loop_lag.run())
                group.create_task(self._record())
        finally:
            self.close()

    def close(self) -> None:
        self._finish_dip()
        self._writer.shutdown(wait=True)

    async def tick(self) -> None:
        metrics = await self._console.metrics()
        rows = self._pipeline.frame_trace.take()
        loop_lag_ms = self._loop_lag.take()
        link = self._link_change()
        if metrics.get("delivered") is None:
            self._finish_dip()
            return
        now = self._clock()
        self._write(DevLog.METRICS, [self._metrics_row(now, metrics, link, loop_lag_ms)])
        self._write(DevLog.FRAMES, [self._frame_row(row) for row in rows])
        if self._pipeline.source not in WATCHED_SOURCES:
            self._finish_dip()
            return
        dip = self._detector.observe(self._second(now, metrics, rows, link, loop_lag_ms))
        if dip is not None:
            self._report(dip)

    async def _record(self) -> None:
        loop = asyncio.get_running_loop()
        while True:
            next_tick = math.floor(loop.time() / TICK_SECONDS + 1) * TICK_SECONDS
            await asyncio.sleep(next_tick - loop.time())
            await self.tick()

    def _link_change(self) -> ReceiveStats:
        link = self._console.last_link
        previous = self._previous_link
        self._previous_link = link
        if link is None or previous is None:
            return ReceiveStats(0, 0.0)
        return ReceiveStats(
            packets_lost=max(link.packets_lost - previous.packets_lost, 0),
            jitter_ms=link.jitter_ms,
            stalls=max(link.stalls - previous.stalls, 0),
            keyframe_requests=max(link.keyframe_requests - previous.keyframe_requests, 0),
        )

    def _second(
        self, now: float, metrics: Json, rows: list[FrameRow], link: ReceiveStats, loop_lag_ms: float
    ) -> SecondSample:
        outbound = nested(metrics, "phone", "outbound")
        delivered = nested(metrics, "delivered")
        return SecondSample(
            at=now,
            target_fps=self._pipeline.output.fps,
            delivered_fps=number(delivered.get("fps")) or 0.0,
            rows=rows,
            phone_fps=number(outbound.get("framesPerSecond")),
            quality_limitation=text(outbound.get("qualityLimitationReason")),
            lost=link.packets_lost,
            stalls=link.stalls,
            keyframe_requests=link.keyframe_requests,
            loop_lag_ms=loop_lag_ms,
        )

    def _metrics_row(self, now: float, metrics: Json, link: ReceiveStats, loop_lag_ms: float) -> list[CsvValue]:
        received = nested(metrics, "received")
        delivered = nested(metrics, "delivered")
        stages = nested(metrics, "stages")
        outbound = nested(metrics, "phone", "outbound")
        remote = nested(metrics, "phone", "remoteInbound")
        return [
            self._t_ms(now),
            text(metrics.get("at")),
            number(received.get("fps")),
            number(received.get("bitrateKbps")),
            number(received.get("packetsLost")),
            number(received.get("jitterMs")),
            number(delivered.get("fps")),
            number(delivered.get("frames")),
            number(delivered.get("dropped")),
            *stage_values(stages, "decode"),
            *stage_values(stages, "transfer"),
            *stage_values(stages, "color"),
            *stage_values(stages, "deliver"),
            *stage_values(stages, "total"),
            number(nested(metrics, "process").get("cpuPercent")),
            number(outbound.get("framesPerSecond")),
            seconds_as_milliseconds(remote.get("roundTripTime")),
            seconds_as_milliseconds(remote.get("jitter")),
            self._system_cpu_percent(),
            loop_lag_ms,
            link.stalls,
            link.keyframe_requests,
            number(outbound.get("framesEncoded")),
            number(outbound.get("keyFramesEncoded")),
            text(outbound.get("qualityLimitationReason")),
            number(outbound.get("nackCount")),
            number(outbound.get("pliCount")),
            number(outbound.get("frameWidth")),
            number(outbound.get("frameHeight")),
        ]

    def _frame_row(self, row: FrameRow) -> list[CsvValue]:
        return [
            self._t_ms(row.arrived_at),
            row.pts,
            rounded(row.decode_ms),
            rounded(row.transfer_ms),
            rounded(row.color_ms),
            rounded(row.deliver_ms),
            rounded(row.agent_ms),
            row.outcome.value,
        ]

    def _finish_dip(self) -> None:
        dip = self._detector.stop()
        if dip is not None:
            self._report(dip)

    def _report(self, dip: Dip) -> None:
        started_at = iso_milliseconds(self._wall_at(dip.started))
        stages = dip.stages
        self._write(
            DevLog.DIPS,
            [
                [
                    self._t_ms(dip.started),
                    started_at,
                    round(dip.duration_ms),
                    dip.worst_gap_ms,
                    dip.min_fps,
                    dip.cause.value,
                    stages.decode,
                    stages.transfer,
                    stages.color,
                    stages.deliver,
                ]
            ],
        )
        self._events.record(
            DIP_EVENT,
            {
                "startedAt": started_at,
                "durationMs": round(dip.duration_ms),
                "worstGapMs": dip.worst_gap_ms,
                "minFps": dip.min_fps,
                "cause": dip.cause.value,
                "stages": {
                    "decode": stages.decode,
                    "transfer": stages.transfer,
                    "color": stages.color,
                    "deliver": stages.deliver,
                },
                "file": self._files.name(DevLog.FRAMES),
            },
        )

    def _write(self, log: DevLog, rows: list[list[CsvValue]]) -> None:
        if not rows:
            return
        now = self._clock()
        prune = self._pruned_at is None or now - self._pruned_at >= PRUNE_SECONDS
        if prune:
            self._pruned_at = now
        self._writer.submit(self._write_in_thread, log, rows, prune)

    def _write_in_thread(self, log: DevLog, rows: list[list[CsvValue]], prune: bool) -> None:
        try:
            self._files.append(log, rows)
            if prune:
                self._files.prune()
        except OSError:
            logger.exception("Could not write the developer log %s", log)

    def _t_ms(self, moment: float) -> int:
        return round((moment - self._origin) * MILLISECONDS_PER_SECOND)

    def _wall_at(self, moment: float) -> datetime:
        return self._wall_clock() - timedelta(seconds=self._clock() - moment)


def nested(data: Json, *keys: str) -> Json:
    current = data
    for key in keys:
        value = current.get(key)
        if not isinstance(value, Mapping):
            return {}
        current = cast(Json, value)
    return current


def stage_values(stages: Json, stage: str) -> tuple[CsvValue, CsvValue]:
    summary = nested(stages, stage)
    return number(summary.get("median")), number(summary.get("p95"))


def number(value: object) -> float | int | None:
    if isinstance(value, bool):
        return None
    return value if isinstance(value, int | float) else None


def text(value: object) -> str | None:
    return value if isinstance(value, str) else None


def rounded(value: float | None) -> float | None:
    return None if value is None else round(value, 2)


def seconds_as_milliseconds(value: object) -> float | None:
    seconds = number(value)
    return None if seconds is None else round(seconds * MILLISECONDS_PER_SECOND, 1)
