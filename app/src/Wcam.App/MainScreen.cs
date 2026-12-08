namespace Wcam.App;

internal enum StateMark
{
    Live,
    Frozen,
    Off,
    Waiting,
    Confirming,
}

internal enum Stage
{
    Empty,
    Code,
    Confirmation,
    Image,
    CameraOff,
}

internal enum Source
{
    Back,
    Front,
    Videos,
}

internal enum WaitingNotice
{
    None,
    LastFrame,
    VideoRunning,
}

internal sealed record ScreenState(
    StateMark Mark,
    string TitleKey,
    string TextKey,
    Stage Stage,
    bool ShowControls,
    bool CanDisconnect,
    Source Source,
    bool Frozen,
    bool CameraOff,
    bool Mirror,
    bool CanFreeze,
    bool CanTurnCameraOff,
    bool CanChooseCamera)
{
    public WaitingNotice Notice { get; init; }

    public bool ShowTimeline => ShowControls && Source == Source.Videos;
}

internal static class MainScreen
{
    private static readonly Dictionary<string, string> CameraProblemKeys = new()
    {
        ["driver_missing"] = "console.virtual_camera_driver_missing",
        ["device_in_use"] = "console.virtual_camera_device_in_use",
    };

    public static ScreenState From(AgentLifecycle lifecycle, AgentStatus status, bool videosChosen)
    {
        ScreenState? stopped = Unavailable(lifecycle);
        if (stopped is not null)
        {
            return stopped;
        }
        ScreenState state = Running(status, videosChosen);
        if (!status.CameraActive)
        {
            return state with
            {
                Mark = StateMark.Waiting,
                TitleKey = "state.problem",
                TextKey = CameraProblemKeys.GetValueOrDefault(status.CameraProblem ?? string.Empty, "console.virtual_camera_error"),
            };
        }
        return state;
    }

    public static ScreenState ForWindow(AgentLifecycle lifecycle, AgentStatus status, bool videosChosen)
    {
        ScreenState state = From(lifecycle, status, videosChosen);
        bool videoWithoutPhone = lifecycle == AgentLifecycle.Running && status.CameraActive
            && status.VideoActive && !status.HasSession;
        if (!videoWithoutPhone)
        {
            return state;
        }
        return Empty("app.status_waiting", "app.status_waiting_text") with
        {
            Stage = Stage.Code,
            Notice = WaitingNotice.VideoRunning,
            Source = Source.Videos,
            Frozen = status.Controls.Frozen,
            CanFreeze = true,
        };
    }

    private static ScreenState? Unavailable(AgentLifecycle lifecycle) => lifecycle switch
    {
        AgentLifecycle.Starting => Empty("app.status_starting", "app.status_starting_text"),
        AgentLifecycle.Restarting => Empty("tray.agent_restarting", "app.status_starting_text"),
        AgentLifecycle.Stopped => Empty("state.problem", "tray.agent_stopped"),
        AgentLifecycle.NoNetwork => Empty("state.problem", "tray.agent_no_network"),
        AgentLifecycle.PortBusy => Empty("state.problem", "tray.agent_port_busy"),
        _ => null,
    };

    private static ScreenState Running(AgentStatus status, bool videosChosen)
    {
        Controls controls = status.Controls;
        if (status.VideoActive)
        {
            return Controlled(status, Source.Videos) with
            {
                Mark = controls.Frozen ? StateMark.Frozen : StateMark.Live,
                TitleKey = controls.Frozen ? "app.status_paused" : "app.status_live",
                TextKey = controls.Frozen ? "app.status_paused_text" : "app.status_video",
            };
        }
        if (!status.HasSession)
        {
            return Empty("app.status_waiting", "app.status_waiting_text") with
            {
                Stage = Stage.Code,
                Notice = status.ShowsLastFrame ? WaitingNotice.LastFrame : WaitingNotice.None,
            };
        }
        if (status.Confirming)
        {
            return Empty("state.confirming", "console.confirm_title") with
            {
                Mark = StateMark.Confirming,
                Stage = Stage.Confirmation,
                CanDisconnect = true,
            };
        }
        if (!status.Live)
        {
            return Empty("console.state_connecting", "app.status_connecting") with { CanDisconnect = true };
        }
        Source source = videosChosen ? Source.Videos : controls.Facing == Facing.User ? Source.Front : Source.Back;
        ScreenState live = Controlled(status, source);
        if (controls.CameraOff)
        {
            return live with
            {
                Mark = StateMark.Off,
                TitleKey = "state.camera_off",
                TextKey = "app.status_camera_off",
                Stage = Stage.CameraOff,
            };
        }
        if (controls.Frozen)
        {
            return live with { Mark = StateMark.Frozen, TitleKey = "app.status_paused", TextKey = "app.status_paused_text" };
        }
        bool front = controls.Facing == Facing.User;
        if (source == Source.Videos && !status.TimelineHasClips)
        {
            return live with { TextKey = front ? "app.status_video_empty_front" : "app.status_video_empty" };
        }
        return live with { TextKey = front ? "app.status_live_front" : "app.status_live_back" };
    }

    private static ScreenState Controlled(AgentStatus status, Source source)
    {
        Controls controls = status.Controls;
        bool phoneCamera = status.Live && !status.VideoActive;
        return new ScreenState(
            StateMark.Live,
            "app.status_live",
            "app.status_live_back",
            Stage.Image,
            ShowControls: true,
            CanDisconnect: status.HasSession,
            source,
            controls.Frozen,
            controls.CameraOff,
            controls.Mirror,
            CanFreeze: !controls.CameraOff,
            CanTurnCameraOff: phoneCamera,
            CanChooseCamera: status.Live);
    }

    private static ScreenState Empty(string titleKey, string textKey) => new(
        StateMark.Waiting,
        titleKey,
        textKey,
        Stage.Empty,
        ShowControls: false,
        CanDisconnect: false,
        Source.Back,
        Frozen: false,
        CameraOff: false,
        Mirror: false,
        CanFreeze: false,
        CanTurnCameraOff: false,
        CanChooseCamera: false);
}
