namespace Wcam.App;

internal sealed record OverlayView(
    StateMark Mark,
    string TitleKey,
    string TextKey,
    bool ShowElapsed,
    bool ShowControls,
    bool ShowCameraOffCover,
    bool ShowCode,
    bool Frozen,
    bool CameraOff,
    string PauseKey,
    string CameraKey,
    bool CanFreeze,
    bool CanTurnCameraOff,
    bool CanChooseCamera,
    Source Source)
{
    public static OverlayView From(ScreenState state, AgentStatus status) => new(
        state.Mark,
        state.TitleKey,
        state.TextKey,
        ShowElapsed: state.ShowControls && status.Live && status.SessionStartedAt is not null,
        state.ShowControls,
        ShowCameraOffCover: state.Stage == Stage.CameraOff,
        ShowCode: state.Stage == Stage.Code,
        state.Frozen,
        state.CameraOff,
        PauseKey: state.Frozen ? "app.resume_picture" : "app.pause_picture",
        CameraKey: state.CameraOff ? "controls.camera_on" : "controls.camera_off",
        state.CanFreeze,
        state.CanTurnCameraOff,
        state.CanChooseCamera,
        state.Source);
}
