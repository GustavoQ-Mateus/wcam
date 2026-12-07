import json
from datetime import UTC, datetime
from pathlib import Path

import pytest

from tests.conftest import opened_pipeline, services
from tests.fakes import FakePeerFactory
from tests.unit.test_dev_console import live_agent
from tests.unit.test_pipeline import phone_frame
from tests.unit.test_session_manager import confirm_on_both_sides, session_request
from wcam.diagnostics.dev_console import DevConsole
from wcam.diagnostics.dev_log_files import HEADERS, DevLog, DevLogFiles
from wcam.diagnostics.dev_recorder import DIP_EVENT, DevRecorder
from wcam.diagnostics.dips import DIP_MERGE_SECONDS, DIP_WARMUP_SECONDS
from wcam.diagnostics.frame_trace import FrameTrace
from wcam.media.camera_format import CameraFormatControl
from wcam.process_monitor import CpuMonitor
from wcam.services import AgentServices
from wcam.sessions.manager import SessionManager

STARTED_AT = datetime(2026, 12, 7, 10, 0, tzinfo=UTC)
FPS = 30
GAP_SECONDS = 0.3


class SteppingClock:
    def __init__(self) -> None:
        self.now = 1000.0

    def __call__(self) -> float:
        return self.now


class TracedSecond:
    def __init__(self, trace: FrameTrace, clock: SteppingClock) -> None:
        self._trace = trace
        self._clock = clock
        self._pts = 0

    def frames(self, count: int, gap_after: int | None = None) -> None:
        step = 1 / FPS
        for index in range(count):
            self._clock.now += GAP_SECONDS if index == gap_after else step
            self._pts += 1
            self._trace.arrived(self._pts)
            self._trace.decoded(self._pts, 4.0, 1.0)
            self._trace.colored(self._pts, 2.0)
            self._trace.delivered(self._pts, 0.5, shown=True)


async def recording_agent(tmp_path: Path) -> tuple[AgentServices, DevRecorder, SteppingClock, TracedSecond]:
    factory = FakePeerFactory()
    agent = await live_agent(factory)
    agent.pipeline.start_phone()
    agent.pipeline.deliver(phone_frame(), submitted_at=0.0)
    clock = SteppingClock()
    agent.pipeline.frame_trace = FrameTrace(clock)
    recorder = DevRecorder(
        DevLogFiles(tmp_path, STARTED_AT),
        agent.pipeline,
        agent.dev_console,
        agent.dev_events,
        lambda: 12.5,
        clock=clock,
        wall_clock=lambda: STARTED_AT,
    )
    return agent, recorder, clock, TracedSecond(agent.pipeline.frame_trace, clock)


def written_files(folder: Path) -> list[Path]:
    return list(folder.iterdir())


def csv_lines(folder: Path, log: DevLog) -> list[str]:
    [path] = folder.glob(f"{log}-*.csv")
    return path.read_text(encoding="utf-8").splitlines()


async def steady_metrics(self: DevConsole) -> dict[str, object]:
    return {"at": STARTED_AT.isoformat(), "delivered": {"fps": FPS, "frames": 0, "dropped": 0}}


async def test_forced_dip_is_written_to_the_dips_file_and_sent_to_the_developer_console(
    tmp_path: Path, monkeypatch: pytest.MonkeyPatch
) -> None:
    monkeypatch.setattr(DevConsole, "metrics", steady_metrics)
    agent, recorder, _, second = await recording_agent(tmp_path)
    listening = agent.dev_events.subscribe()
    for _ in range(int(DIP_WARMUP_SECONDS) + 1):
        second.frames(FPS)
        await recorder.tick()

    second.frames(FPS - 8, gap_after=10)
    await recorder.tick()
    for _ in range(int(DIP_MERGE_SECONDS) + 1):
        second.frames(FPS)
        await recorder.tick()
    recorder.close()

    dips = csv_lines(tmp_path, DevLog.DIPS)
    assert dips[0] == ",".join(HEADERS[DevLog.DIPS])
    assert len(dips) == 2
    events = [listening.get_nowait() for _ in range(listening.qsize())]
    [dip] = [event for event in events if event.kind == DIP_EVENT]
    assert dip.data["file"] == "frames-20261207T100000Z.csv"
    assert dip.data["worstGapMs"] == round(GAP_SECONDS * 1000, 1)
    json.dumps(dip.data)


async def test_every_second_and_every_frame_are_written_while_delivering(tmp_path: Path) -> None:
    _, recorder, _, second = await recording_agent(tmp_path)

    second.frames(FPS)
    await recorder.tick()
    recorder.close()

    metrics = csv_lines(tmp_path, DevLog.METRICS)
    frames = csv_lines(tmp_path, DevLog.FRAMES)
    assert len(metrics) == 2
    assert len(metrics[1].split(",")) == len(HEADERS[DevLog.METRICS])
    assert len(frames) == FPS + 1
    assert frames[1].endswith(",delivered")


async def test_nothing_is_written_without_delivery(tmp_path: Path) -> None:
    agent = services()
    recorder = DevRecorder(
        DevLogFiles(tmp_path, STARTED_AT), agent.pipeline, agent.dev_console, agent.dev_events, lambda: 0.0
    )

    await recorder.tick()
    recorder.close()

    assert written_files(tmp_path) == []


async def test_without_dev_tools_there_is_no_recorder() -> None:
    agent = await live_agent(FakePeerFactory())

    assert agent.dev_recorder is None
    assert agent.pipeline.frame_trace.enabled is False


async def test_dev_tools_ask_the_live_phone_for_statistics_without_a_listener(tmp_path: Path) -> None:
    factory = FakePeerFactory()
    pipeline = opened_pipeline()
    agent = AgentServices(
        SessionManager(factory),
        pipeline,
        CpuMonitor(),
        CameraFormatControl(pipeline),
        dev_log_folder=tmp_path,
    )
    manager = agent.manager

    await manager.create_session(session_request(manager.open_pairing().token))
    factory.last.events.on_connected()
    confirm_on_both_sides(manager, factory)

    assert {"type": "stats_request", "enabled": True} in factory.last.sent
    assert agent.dev_recorder is not None
    assert agent.pipeline.frame_trace.enabled is True
