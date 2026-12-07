from dataclasses import replace

from wcam.diagnostics.dips import (
    DIP_MERGE_SECONDS,
    DIP_WARMUP_SECONDS,
    LOOP_LAG_LIMIT_MS,
    Dip,
    DipCause,
    DipDetector,
    SecondSample,
)
from wcam.diagnostics.frame_trace import FrameOutcome, FrameRow

FPS = 30
FRAME_SECONDS = 1 / FPS
SLOW_DECODE_MS = 70.0


def frame_rows(start: float, count: int, decode_ms: float = 5.0, step: float = FRAME_SECONDS) -> list[FrameRow]:
    return [
        FrameRow(
            arrived_at=start + index * step,
            pts=index,
            decode_ms=decode_ms,
            transfer_ms=1.0,
            color_ms=2.0,
            deliver_ms=0.5,
            finished_at=start + index * step + 0.01,
            outcome=FrameOutcome.DELIVERED,
        )
        for index in range(count)
    ]


def calm(at: float) -> SecondSample:
    return SecondSample(at=at, target_fps=FPS, delivered_fps=FPS, rows=frame_rows(at - 1, FPS))


def warmed_detector() -> tuple[DipDetector, float]:
    detector = DipDetector()
    at = 1.0
    while at <= 1.0 + DIP_WARMUP_SECONDS:
        detector.observe(calm(at))
        at += 1
    return detector, at


def closed_dip(detector: DipDetector, at: float, sample: SecondSample) -> Dip | None:
    detector.observe(sample)
    dip = None
    while dip is None and at < sample.at + DIP_MERGE_SECONDS + 2:
        at += 1
        dip = detector.observe(calm(at))
    return dip


def gap_second(at: float) -> SecondSample:
    rows = frame_rows(at - 1, 10) + frame_rows(at - 1 + 10 * FRAME_SECONDS + 0.2, 14)
    return SecondSample(at=at, target_fps=FPS, delivered_fps=24, rows=rows)


def slow_second(at: float, decode_ms: float) -> SecondSample:
    rows = frame_rows(at - 1, 20, decode_ms=decode_ms, step=1 / 20)
    return SecondSample(at=at, target_fps=FPS, delivered_fps=20, rows=rows)


def test_frame_gap_above_limit_opens_a_dip() -> None:
    detector, at = warmed_detector()

    dip = closed_dip(detector, at, gap_second(at))

    assert dip is not None
    assert dip.worst_gap_ms > 200
    assert dip.min_fps == 24


def test_short_jitter_below_limit_is_not_a_dip() -> None:
    detector, at = warmed_detector()
    rows = frame_rows(at - 1, 15) + frame_rows(at - 1 + 15 * FRAME_SECONDS + 0.04, 15)

    dips = [detector.observe(SecondSample(at=at, target_fps=FPS, delivered_fps=FPS, rows=rows))]
    dips += [detector.observe(calm(at + step)) for step in range(1, 5)]

    assert dips == [None] * 5


def test_gap_during_warmup_is_ignored() -> None:
    detector = DipDetector()

    detector.observe(gap_second(1.0))

    assert detector.stop() is None


def test_close_dips_merge_into_one() -> None:
    detector, at = warmed_detector()
    detector.observe(gap_second(at))
    detector.observe(calm(at + 1))

    dip = closed_dip(detector, at + 2, gap_second(at + 2))

    assert dip is not None
    assert dip.ended - dip.started > 2


def test_dip_with_phone_encoder_drop_is_blamed_on_phone() -> None:
    detector, at = warmed_detector()

    dip = closed_dip(detector, at, replace(gap_second(at), phone_fps=20.0, lost=3))

    assert dip is not None
    assert dip.cause is DipCause.PHONE


def test_dip_with_quality_limitation_is_blamed_on_phone() -> None:
    detector, at = warmed_detector()

    dip = closed_dip(detector, at, replace(gap_second(at), phone_fps=30.0, quality_limitation="cpu"))

    assert dip is not None
    assert dip.cause is DipCause.PHONE


def test_dip_with_packet_loss_is_blamed_on_network() -> None:
    detector, at = warmed_detector()

    dip = closed_dip(detector, at, replace(gap_second(at), phone_fps=30.0, quality_limitation="none", stalls=1))

    assert dip is not None
    assert dip.cause is DipCause.NETWORK


def test_dip_with_late_arrival_and_calm_loop_is_blamed_on_network() -> None:
    detector, at = warmed_detector()

    dip = closed_dip(detector, at, replace(gap_second(at), phone_fps=30.0))

    assert dip is not None
    assert dip.cause is DipCause.NETWORK


def test_dip_with_late_arrival_and_slow_loop_is_blamed_on_the_agent_loop() -> None:
    detector, at = warmed_detector()

    dip = closed_dip(detector, at, replace(gap_second(at), loop_lag_ms=LOOP_LAG_LIMIT_MS * 3))

    assert dip is not None
    assert dip.cause is DipCause.AGENT_LOOP


def test_dip_with_regular_arrival_and_slow_decode_is_blamed_on_decode() -> None:
    detector, at = warmed_detector()

    dip = closed_dip(detector, at, slow_second(at, SLOW_DECODE_MS))

    assert dip is not None
    assert dip.cause is DipCause.DECODE
    assert dip.stages.decode == SLOW_DECODE_MS


def test_dip_with_no_evidence_has_unknown_cause() -> None:
    detector, at = warmed_detector()

    dip = closed_dip(detector, at, slow_second(at, 5.0))

    assert dip is not None
    assert dip.cause is DipCause.UNKNOWN


def test_stopping_closes_an_open_dip() -> None:
    detector, at = warmed_detector()
    detector.observe(gap_second(at))

    dip = detector.stop()

    assert dip is not None
