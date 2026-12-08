namespace Wcam.App.Tests;

public class MainScreenTests
{
    private static readonly Controls Normal = new(false, false, false, Facing.Environment);
    private static readonly AgentStatus Live = new(true, "phone", "live", Normal, false, false);

    [Fact]
    public void StartingAgent_ShowsTheWaitingMarkWithoutControls()
    {
        ScreenState state = MainScreen.From(AgentLifecycle.Starting, AgentStatus.Unknown, false);

        Assert.Equal(StateMark.Waiting, state.Mark);
        Assert.Equal("app.status_starting", state.TitleKey);
        Assert.Equal(Stage.Empty, state.Stage);
        Assert.False(state.ShowControls);
    }

    [Fact]
    public void AgentWithoutNetwork_ExplainsTheNetwork()
    {
        ScreenState state = MainScreen.From(AgentLifecycle.NoNetwork, Live, false);

        Assert.Equal("tray.agent_no_network", state.TextKey);
        Assert.False(state.ShowControls);
    }

    [Fact]
    public void NoSession_ShowsTheCodeToScan()
    {
        ScreenState state = MainScreen.From(AgentLifecycle.Running, Live with { SessionState = null }, false);

        Assert.Equal(Stage.Code, state.Stage);
        Assert.Equal("app.status_waiting", state.TitleKey);
        Assert.False(state.CanDisconnect);
    }

    [Fact]
    public void LastFrameWithoutPhone_ShowsTheLastFrameNoticeBesideTheCode()
    {
        AgentStatus status = AgentStatus.Parse(
            "{\"virtualCamera\":{\"state\":\"active\",\"source\":\"last_frame\"},\"session\":null}");

        ScreenState state = MainScreen.From(AgentLifecycle.Running, status, false);

        Assert.Equal(Stage.Code, state.Stage);
        Assert.Equal(WaitingNotice.LastFrame, state.Notice);
    }

    [Fact]
    public void PlaceholderWithoutPhone_ShowsNoNotice()
    {
        ScreenState state = MainScreen.From(
            AgentLifecycle.Running, Live with { SessionState = null, CameraSource = "placeholder" }, false);

        Assert.Equal(WaitingNotice.None, state.Notice);
    }

    [Fact]
    public void PhoneConnectingOverTheLastFrame_HidesTheNotice()
    {
        AgentStatus status = Live with { SessionState = AgentStatus.ConfirmingState, CameraSource = "last_frame" };

        ScreenState state = MainScreen.From(AgentLifecycle.Running, status, false);

        Assert.Equal(WaitingNotice.None, state.Notice);
    }

    [Fact]
    public void SessionAwaitingConfirmation_ShowsTheConfirmationWithDisconnect()
    {
        ScreenState state = MainScreen.From(AgentLifecycle.Running, Live with { SessionState = "awaiting_confirmation" }, false);

        Assert.Equal(Stage.Confirmation, state.Stage);
        Assert.Equal("state.confirming", state.TitleKey);
        Assert.True(state.CanDisconnect);
        Assert.False(state.ShowControls);
    }

    [Fact]
    public void ConnectingSession_ShowsNoControls()
    {
        ScreenState state = MainScreen.From(AgentLifecycle.Running, Live with { SessionState = "connecting" }, false);

        Assert.Equal("console.state_connecting", state.TitleKey);
        Assert.Equal(Stage.Empty, state.Stage);
    }

    [Fact]
    public void LiveBackCamera_ShowsTheGreenCircleAndTheBackSource()
    {
        ScreenState state = MainScreen.From(AgentLifecycle.Running, Live, false);

        Assert.Equal(StateMark.Live, state.Mark);
        Assert.Equal("app.status_live_back", state.TextKey);
        Assert.Equal(Source.Back, state.Source);
        Assert.Equal(Stage.Image, state.Stage);
        Assert.True(state.ShowControls);
    }

    [Fact]
    public void LiveFrontCamera_SelectsTheFrontSource()
    {
        ScreenState state = MainScreen.From(AgentLifecycle.Running, Live with { Controls = Normal with { Facing = Facing.User } }, false);

        Assert.Equal(Source.Front, state.Source);
        Assert.Equal("app.status_live_front", state.TextKey);
    }

    [Fact]
    public void FrozenImage_ShowsTheSquareMark()
    {
        ScreenState state = MainScreen.From(AgentLifecycle.Running, Live with { Controls = Normal with { Frozen = true } }, false);

        Assert.Equal(StateMark.Frozen, state.Mark);
        Assert.Equal("app.status_paused", state.TitleKey);
        Assert.True(state.Frozen);
    }

    [Fact]
    public void CameraOff_ShowsTheRingAndDisablesFreezing()
    {
        ScreenState state = MainScreen.From(AgentLifecycle.Running, Live with { Controls = Normal with { CameraOff = true } }, false);

        Assert.Equal(StateMark.Off, state.Mark);
        Assert.Equal(Stage.CameraOff, state.Stage);
        Assert.False(state.CanFreeze);
        Assert.True(state.CanTurnCameraOff);
    }

    [Fact]
    public void VideosChosenWithoutTimeline_SaysTheBackCameraContinues()
    {
        ScreenState state = MainScreen.From(AgentLifecycle.Running, Live, videosChosen: true);

        Assert.Equal(Source.Videos, state.Source);
        Assert.True(state.ShowTimeline);
        Assert.Equal("app.status_video_empty", state.TextKey);
    }

    [Fact]
    public void VideosChosenWithoutTimelineOnFrontCamera_SaysTheFrontCameraContinues()
    {
        ScreenState state = MainScreen.From(
            AgentLifecycle.Running,
            Live with { Controls = Normal with { Facing = Facing.User } },
            videosChosen: true);

        Assert.Equal("app.status_video_empty_front", state.TextKey);
    }

    [Fact]
    public void SessionAwaitingConfirmation_ShowsTheConfirmingMark()
    {
        ScreenState state = MainScreen.From(AgentLifecycle.Running, Live with { SessionState = "awaiting_confirmation" }, false);

        Assert.Equal(StateMark.Confirming, state.Mark);
    }

    [Fact]
    public void ActiveVideo_SelectsVideosAndBlocksTheCameraControls()
    {
        ScreenState state = MainScreen.From(AgentLifecycle.Running, Live with { VideoActive = true }, false);

        Assert.Equal(Source.Videos, state.Source);
        Assert.Equal("app.status_video", state.TextKey);
        Assert.False(state.CanTurnCameraOff);
        Assert.True(state.CanFreeze);
    }

    [Fact]
    public void ActiveVideoWithoutPhone_KeepsTrayControlsButNoDisconnect()
    {
        ScreenState state = MainScreen.From(AgentLifecycle.Running, Live with { SessionState = null, VideoActive = true }, false);

        Assert.True(state.ShowControls);
        Assert.False(state.CanDisconnect);
        Assert.False(state.CanChooseCamera);
    }

    [Fact]
    public void ActiveVideoWithoutPhone_ShowsTheCodeWithTheVideoNoticeInTheWindow()
    {
        AgentStatus status = Live with { SessionState = null, VideoActive = true, Controls = Normal with { Mirror = true } };

        ScreenState state = MainScreen.ForWindow(AgentLifecycle.Running, status, false);

        Assert.Equal(Stage.Code, state.Stage);
        Assert.Equal(WaitingNotice.VideoRunning, state.Notice);
        Assert.False(state.ShowControls);
        Assert.False(state.Mirror);
        Assert.True(state.CanFreeze);
    }

    [Fact]
    public void PausedVideoWithoutPhone_KeepsThePauseStateInTheWindowNotice()
    {
        AgentStatus status = Live with { SessionState = null, VideoActive = true, Controls = Normal with { Frozen = true } };

        ScreenState state = MainScreen.ForWindow(AgentLifecycle.Running, status, false);

        Assert.True(state.Frozen);
    }

    [Fact]
    public void ActiveVideoWithPhone_KeepsTheVideoScreenInTheWindow()
    {
        ScreenState state = MainScreen.ForWindow(AgentLifecycle.Running, Live with { VideoActive = true }, false);

        Assert.Equal(Stage.Image, state.Stage);
        Assert.Equal(WaitingNotice.None, state.Notice);
        Assert.True(state.ShowControls);
    }

    [Fact]
    public void LastFrameWithoutPhone_KeepsTheLastFrameNoticeInTheWindow()
    {
        AgentStatus status = Live with { SessionState = null, CameraSource = AgentStatus.LastFrameSource };

        ScreenState state = MainScreen.ForWindow(AgentLifecycle.Running, status, false);

        Assert.Equal(WaitingNotice.LastFrame, state.Notice);
    }

    [Fact]
    public void UnavailableVirtualCamera_ExplainsTheReason()
    {
        ScreenState state = MainScreen.From(
            AgentLifecycle.Running,
            Live with { CameraActive = false, CameraProblem = "device_in_use" },
            false);

        Assert.Equal("state.problem", state.TitleKey);
        Assert.Equal("console.virtual_camera_device_in_use", state.TextKey);
        Assert.Equal(StateMark.Waiting, state.Mark);
    }

    [Fact]
    public void MirroredImage_ShowsTheMirrorPressed()
    {
        AgentStatus status = Live with { Controls = Live.Controls with { Mirror = true } };

        ScreenState state = MainScreen.From(AgentLifecycle.Running, status, false);

        Assert.True(state.Mirror);
    }

    [Fact]
    public void ImageNotMirrored_ShowsTheMirrorReleased()
    {
        ScreenState state = MainScreen.From(AgentLifecycle.Running, Live, false);

        Assert.False(state.Mirror);
    }

    [Fact]
    public void MirroredVideosWithoutPhone_ShowTheMirrorPressedInTheTray()
    {
        AgentStatus status = Live with
        {
            SessionState = null,
            VideoActive = true,
            Controls = Live.Controls with { Mirror = true },
        };

        ScreenState state = MainScreen.From(AgentLifecycle.Running, status, false);

        Assert.True(state.ShowControls);
        Assert.True(state.Mirror);
    }
}
