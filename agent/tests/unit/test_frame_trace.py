from wcam.diagnostics.frame_trace import UNFINISHED_SECONDS, FrameOutcome, FrameTrace

PTS = 3000


class SteppingClock:
    def __init__(self) -> None:
        self.now = 100.0

    def __call__(self) -> float:
        return self.now


def enabled_trace() -> tuple[FrameTrace, SteppingClock]:
    clock = SteppingClock()
    trace = FrameTrace(clock)
    trace.enabled = True
    return trace, clock


def test_delivered_frame_joins_every_stage_by_pts() -> None:
    trace, clock = enabled_trace()

    trace.arrived(PTS)
    trace.decoded(PTS, 4.0, 1.5)
    trace.colored(PTS, 2.0)
    clock.now += 0.02
    trace.delivered(PTS, 0.5, shown=True)

    [row] = trace.take()
    assert (row.pts, row.decode_ms, row.transfer_ms, row.color_ms, row.deliver_ms) == (PTS, 4.0, 1.5, 2.0, 0.5)
    assert row.outcome is FrameOutcome.DELIVERED
    assert row.agent_ms is not None
    assert round(row.agent_ms) == 20


def test_frame_replaced_in_the_queue_is_dropped() -> None:
    trace, _ = enabled_trace()
    trace.arrived(PTS)

    trace.dropped(PTS)

    assert [row.outcome for row in trace.take()] == [FrameOutcome.DROPPED]


def test_frame_never_finished_is_reported_as_unfinished() -> None:
    trace, clock = enabled_trace()
    trace.arrived(PTS)

    clock.now += UNFINISHED_SECONDS + 0.1

    assert [row.outcome for row in trace.take()] == [FrameOutcome.UNFINISHED]


def test_disabled_trace_records_nothing() -> None:
    trace = FrameTrace()

    trace.arrived(PTS)
    trace.delivered(PTS, 0.5, shown=True)

    assert trace.take() == []
