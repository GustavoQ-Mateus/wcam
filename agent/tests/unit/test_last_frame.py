import asyncio

import pytest

from tests.conftest import console_app, console_client
from tests.fakes import FakePeerFactory
from tests.unit.test_controls import RecordingOutput, live_manager_with_output
from tests.unit.test_pipeline import SEED, SteppingClock, live_pipeline, phone_frame
from tests.unit.test_session_manager import session_request
from wcam.config import Settings
from wcam.media.pipeline import FrameSource
from wcam.media.placeholder import black_nv12
from wcam.sessions.manager import EndReason, SessionManager
from wcam.virtualcam.sink import OUTPUT_HEIGHT, OUTPUT_WIDTH

LONG_GAP_SECONDS = 60.0


def placeholder_bytes() -> bytes:
    return black_nv12(OUTPUT_WIDTH, OUTPUT_HEIGHT).tobytes()


def test_phone_frame_kept_after_the_session_drops_is_sent_as_last_frame() -> None:
    pipeline, sink = live_pipeline()
    pipeline.deliver(phone_frame())
    sent = sink.last_frame

    pipeline.keep_last_frame()
    pipeline.deliver(None)

    assert pipeline.source is FrameSource.LAST_FRAME
    assert sink.last_frame is sent


def test_last_frame_keeps_the_mirror_that_was_applied() -> None:
    pipeline, sink = live_pipeline()
    pipeline.apply_controls(frozen=False, camera_off=False, mirror=True)
    pipeline.deliver(phone_frame())
    mirrored = sink.last_frame

    pipeline.keep_last_frame()
    pipeline.apply_controls(frozen=False, camera_off=False, mirror=False)
    pipeline.deliver(None)

    assert sink.last_frame is mirrored


def test_held_image_becomes_the_last_frame() -> None:
    pipeline, sink = live_pipeline()
    pipeline.deliver(phone_frame())
    pipeline.apply_controls(frozen=True, camera_off=False, mirror=False)
    pipeline.deliver(phone_frame(seed=SEED + 1))
    held = sink.last_frame

    pipeline.keep_last_frame()
    pipeline.apply_controls(frozen=False, camera_off=False, mirror=False)
    pipeline.deliver(None)

    assert pipeline.source is FrameSource.LAST_FRAME
    assert sink.last_frame is held


def test_long_frozen_image_becomes_the_last_frame() -> None:
    clock = SteppingClock()
    pipeline, sink = live_pipeline(clock)
    pipeline.deliver(phone_frame())
    frozen = sink.last_frame
    clock.now += LONG_GAP_SECONDS
    pipeline.deliver(None)

    pipeline.keep_last_frame()
    pipeline.deliver(None)

    assert pipeline.source is FrameSource.LAST_FRAME
    assert sink.last_frame is frozen


def test_camera_off_keeps_no_last_frame() -> None:
    pipeline, sink = live_pipeline()
    pipeline.deliver(phone_frame())
    pipeline.apply_controls(frozen=False, camera_off=True, mirror=False)
    pipeline.deliver(None)

    pipeline.keep_last_frame()
    pipeline.stop_phone()
    pipeline.apply_controls(frozen=False, camera_off=False, mirror=False)
    pipeline.deliver(None)

    assert pipeline.source is FrameSource.PLACEHOLDER
    assert sink.last_frame is not None
    assert sink.last_frame.tobytes() == placeholder_bytes()


def test_active_video_keeps_no_last_frame() -> None:
    pipeline, _ = live_pipeline()
    pipeline.deliver(phone_frame())
    pipeline.start_video()

    pipeline.keep_last_frame()
    pipeline.stop_video()
    pipeline.stop_phone()
    pipeline.deliver(None)

    assert pipeline.source is FrameSource.PLACEHOLDER


def test_new_phone_delivering_frames_replaces_the_last_frame() -> None:
    pipeline, _ = live_pipeline()
    pipeline.deliver(phone_frame())
    pipeline.keep_last_frame()

    pipeline.start_phone()
    pipeline.deliver(phone_frame(seed=SEED + 1))
    pipeline.stop_phone()
    pipeline.deliver(None)

    assert pipeline.source is FrameSource.PLACEHOLDER


def test_new_phone_before_its_first_frame_keeps_the_last_frame() -> None:
    pipeline, _ = live_pipeline()
    pipeline.deliver(phone_frame())
    pipeline.keep_last_frame()

    pipeline.start_phone()
    pipeline.deliver(None)

    assert pipeline.source is FrameSource.LAST_FRAME


def test_late_frame_from_the_dropped_session_keeps_the_last_frame() -> None:
    pipeline, _ = live_pipeline()
    pipeline.deliver(phone_frame())
    pipeline.keep_last_frame()

    pipeline.deliver(phone_frame(seed=SEED + 1))

    assert pipeline.source is FrameSource.LAST_FRAME


def test_clearing_the_last_frame_returns_to_the_waiting_image() -> None:
    pipeline, sink = live_pipeline()
    pipeline.deliver(phone_frame())
    pipeline.keep_last_frame()

    pipeline.clear_last_frame()
    pipeline.deliver(None)

    assert pipeline.source is FrameSource.PLACEHOLDER
    assert sink.last_frame is not None
    assert sink.last_frame.tobytes() == placeholder_bytes()


@pytest.mark.parametrize("reason", [EndReason.CONNECTION_FAILED, EndReason.DISCONNECTED_BY_PHONE])
async def test_phone_side_drop_keeps_the_last_frame(reason: EndReason) -> None:
    factory = FakePeerFactory()
    output = RecordingOutput()
    await live_manager_with_output(factory, output)

    factory.last.events.on_lost(reason)
    await asyncio.sleep(0)

    assert output.kept == 1


async def test_disconnecting_on_the_pc_keeps_no_last_frame() -> None:
    factory = FakePeerFactory()
    output = RecordingOutput()
    manager = await live_manager_with_output(factory, output)

    await manager.disconnect()

    assert output.kept == 0


async def test_rejected_phone_keeps_no_last_frame() -> None:
    factory = FakePeerFactory()
    output = RecordingOutput()
    manager = SessionManager(factory, output=output)
    await manager.create_session(session_request(manager.open_pairing().token))
    factory.last.events.on_connected()

    await manager.reject()

    assert output.kept == 0


async def test_drop_before_going_live_keeps_no_last_frame() -> None:
    factory = FakePeerFactory()
    output = RecordingOutput()
    manager = SessionManager(factory, output=output)
    await manager.create_session(session_request(manager.open_pairing().token))
    factory.last.events.on_connected()

    factory.last.events.on_lost(EndReason.CONNECTION_FAILED)
    await asyncio.sleep(0)

    assert output.kept == 0


async def test_phone_drop_shows_the_last_frame_on_the_camera() -> None:
    factory = FakePeerFactory()
    pipeline, sink = live_pipeline()
    await live_manager_with_output(factory, pipeline)
    pipeline.deliver(phone_frame())
    sent = sink.last_frame

    factory.last.events.on_lost(EndReason.CONNECTION_FAILED)
    await asyncio.sleep(0)
    pipeline.deliver(None)

    assert pipeline.source is FrameSource.LAST_FRAME
    assert sink.last_frame is sent


async def test_console_route_clears_the_last_frame(settings: Settings) -> None:
    pipeline, sink = live_pipeline()
    pipeline.deliver(phone_frame())
    pipeline.keep_last_frame()

    async with console_client(console_app(settings, pipeline=pipeline)) as client:
        response = await client.delete("/api/virtual-camera/last-frame")
    pipeline.deliver(None)

    assert response.status_code == 204
    assert sink.last_frame is not None
    assert sink.last_frame.tobytes() == placeholder_bytes()


async def test_console_route_answers_no_content_without_a_last_frame(settings: Settings) -> None:
    async with console_client(console_app(settings)) as client:
        response = await client.delete("/api/virtual-camera/last-frame")

    assert response.status_code == 204
