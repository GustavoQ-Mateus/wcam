import re
from collections.abc import Sequence
from datetime import datetime
from enum import StrEnum
from pathlib import Path

DEV_LOG_MAX_BYTES = 500 * 1024 * 1024
DEV_LOG_FOLDER = "dev"
STAMP_FORMAT = "%Y%m%dT%H%M%SZ"
FILE_PATTERN = re.compile(r"^(metrics|frames|dips)-(\d{8}T\d{6}Z)\.csv$")
ENCODING = "utf-8"

type CsvValue = str | int | float | None


class DevLog(StrEnum):
    METRICS = "metrics"
    FRAMES = "frames"
    DIPS = "dips"


HEADERS: dict[DevLog, tuple[str, ...]] = {
    DevLog.METRICS: (
        "t_ms",
        "at",
        "received_fps",
        "received_kbps",
        "packets_lost",
        "jitter_ms",
        "delivered_fps",
        "delivered_frames",
        "dropped_frames",
        "decode_median_ms",
        "decode_p95_ms",
        "transfer_median_ms",
        "transfer_p95_ms",
        "color_median_ms",
        "color_p95_ms",
        "deliver_median_ms",
        "deliver_p95_ms",
        "total_median_ms",
        "total_p95_ms",
        "cpu_percent",
        "phone_fps",
        "round_trip_ms",
        "phone_jitter_ms",
        "system_cpu_percent",
        "loop_lag_ms",
        "stalls",
        "pli_sent",
        "phone_frames_encoded",
        "phone_key_frames",
        "phone_quality_limitation",
        "phone_nack",
        "phone_pli",
        "phone_width",
        "phone_height",
    ),
    DevLog.FRAMES: (
        "t_ms",
        "pts",
        "decode_ms",
        "transfer_ms",
        "color_ms",
        "deliver_ms",
        "agent_ms",
        "outcome",
    ),
    DevLog.DIPS: (
        "t_ms",
        "started_at",
        "duration_ms",
        "worst_gap_ms",
        "min_fps",
        "cause",
        "decode_p95_ms",
        "transfer_p95_ms",
        "color_p95_ms",
        "deliver_p95_ms",
    ),
}


def csv_value(value: CsvValue) -> str:
    if value is None:
        return ""
    if isinstance(value, float):
        return f"{value:.2f}".rstrip("0").rstrip(".")
    return str(value)


def csv_line(values: Sequence[CsvValue]) -> str:
    return ",".join(csv_value(value) for value in values)


class DevLogFiles:
    def __init__(self, folder: Path, started_at: datetime, max_bytes: int = DEV_LOG_MAX_BYTES) -> None:
        self._folder = folder
        self._max_bytes = max_bytes
        self.stamp = started_at.strftime(STAMP_FORMAT)
        self._opened: set[DevLog] = set()

    def name(self, log: DevLog) -> str:
        return f"{log}-{self.stamp}.csv"

    def append(self, log: DevLog, rows: Sequence[Sequence[CsvValue]]) -> None:
        if not rows:
            return
        lines = [csv_line(row) for row in rows]
        if log not in self._opened:
            self._folder.mkdir(parents=True, exist_ok=True)
            lines.insert(0, ",".join(HEADERS[log]))
            self._opened.add(log)
        with (self._folder / self.name(log)).open("a", encoding=ENCODING, newline="") as file:
            file.write("\n".join(lines) + "\n")

    def prune(self) -> None:
        sessions = self._sessions()
        total = sum(size for files in sessions.values() for _, size in files)
        for stamp in sorted(sessions):
            if total <= self._max_bytes or stamp == self.stamp:
                return
            for path, size in sessions[stamp]:
                path.unlink(missing_ok=True)
                total -= size

    def _sessions(self) -> dict[str, list[tuple[Path, int]]]:
        sessions: dict[str, list[tuple[Path, int]]] = {}
        if not self._folder.is_dir():
            return sessions
        for path in self._folder.iterdir():
            match = FILE_PATTERN.match(path.name)
            if match is None:
                continue
            sessions.setdefault(match.group(2), []).append((path, path.stat().st_size))
        return sessions
