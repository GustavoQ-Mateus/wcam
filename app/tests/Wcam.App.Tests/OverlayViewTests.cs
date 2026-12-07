namespace Wcam.App.Tests;

public class OverlayViewTests
{
    private static readonly Controls Normal = new(false, false, false, Facing.Environment);
    private static readonly AgentStatus Live = new(true, "phone", "live", Normal, false, false)
    {
        SessionStartedAt = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero),
    };

    [Fact]
    public void LivePhone_ShowsTheControlsAndTheConnectedTime()
    {
        OverlayView view = Panel(Live);

        Assert.Equal(StateMark.Live, view.Mark);
        Assert.Equal("app.status_live", view.TitleKey);
        Assert.True(view.ShowControls);
        Assert.True(view.ShowElapsed);
        Assert.Equal("app.pause_picture", view.PauseKey);
        Assert.Equal("controls.camera_off", view.CameraKey);
        Assert.Equal(Source.Back, view.Source);
    }

    [Fact]
    public void FrozenImage_OffersToResume()
    {
        OverlayView view = Panel(Live with { Controls = Normal with { Frozen = true } });

        Assert.Equal(StateMark.Frozen, view.Mark);
        Assert.True(view.Frozen);
        Assert.Equal("app.resume_picture", view.PauseKey);
    }

    [Fact]
    public void CameraOff_CoversThePreviewAndOffersToTurnItOn()
    {
        OverlayView view = Panel(Live with { Controls = Normal with { CameraOff = true } });

        Assert.True(view.ShowCameraOffCover);
        Assert.Equal("controls.camera_on", view.CameraKey);
        Assert.False(view.CanFreeze);
    }

    [Fact]
    public void FrontCamera_SelectsTheFrontSegment()
    {
        OverlayView view = Panel(Live with { Controls = Normal with { Facing = Facing.User } });

        Assert.Equal(Source.Front, view.Source);
    }

    [Fact]
    public void NoPhone_ShowsTheWaitingStateWithTheCodeButton()
    {
        OverlayView view = Panel(Live with { SessionState = null, SessionStartedAt = null });

        Assert.Equal(StateMark.Waiting, view.Mark);
        Assert.Equal("app.status_waiting", view.TitleKey);
        Assert.Equal("app.status_waiting_text", view.TextKey);
        Assert.False(view.ShowControls);
        Assert.False(view.ShowElapsed);
        Assert.True(view.ShowCode);
    }

    private static OverlayView Panel(AgentStatus status) =>
        OverlayView.From(MainScreen.From(AgentLifecycle.Running, status, videosChosen: false), status);
}
