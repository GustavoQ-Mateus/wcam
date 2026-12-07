from datetime import UTC, datetime
from pathlib import Path

from wcam.diagnostics.dev_log_files import HEADERS, DevLog, DevLogFiles

OLDER = datetime(2026, 12, 1, 10, 0, tzinfo=UTC)
CURRENT = datetime(2026, 12, 7, 10, 0, tzinfo=UTC)
ROW_BYTES = 100


def write_session(folder: Path, started_at: datetime, size: int) -> DevLogFiles:
    files = DevLogFiles(folder, started_at)
    for log in DevLog:
        (folder / files.name(log)).write_bytes(b"x" * size)
    return files


def test_file_name_carries_the_start_in_utc(tmp_path: Path) -> None:
    files = DevLogFiles(tmp_path, CURRENT)

    assert files.name(DevLog.FRAMES) == "frames-20261207T100000Z.csv"


def test_header_is_written_once_per_file(tmp_path: Path) -> None:
    files = DevLogFiles(tmp_path, CURRENT)

    files.append(DevLog.DIPS, [[1, "a", None, 2.5]])
    files.append(DevLog.DIPS, [[2, "b", 3, 0.125]])

    lines = (tmp_path / files.name(DevLog.DIPS)).read_text(encoding="utf-8").splitlines()
    assert lines == [",".join(HEADERS[DevLog.DIPS]), "1,a,,2.5", "2,b,3,0.12"]


def test_oldest_session_is_removed_when_the_limit_is_passed(tmp_path: Path) -> None:
    older = write_session(tmp_path, OLDER, ROW_BYTES)
    current = write_session(tmp_path, CURRENT, ROW_BYTES)

    DevLogFiles(tmp_path, CURRENT, max_bytes=ROW_BYTES * 4).prune()

    assert not any((tmp_path / older.name(log)).exists() for log in DevLog)
    assert all((tmp_path / current.name(log)).exists() for log in DevLog)


def test_current_session_is_kept_even_above_the_limit(tmp_path: Path) -> None:
    current = write_session(tmp_path, CURRENT, ROW_BYTES)

    DevLogFiles(tmp_path, CURRENT, max_bytes=ROW_BYTES).prune()

    assert all((tmp_path / current.name(log)).exists() for log in DevLog)


def test_sessions_within_the_limit_are_kept(tmp_path: Path) -> None:
    older = write_session(tmp_path, OLDER, ROW_BYTES)
    write_session(tmp_path, CURRENT, ROW_BYTES)

    DevLogFiles(tmp_path, CURRENT, max_bytes=ROW_BYTES * 6).prune()

    assert all((tmp_path / older.name(log)).exists() for log in DevLog)
