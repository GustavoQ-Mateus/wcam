namespace Wcam.App.Tests;

public class OverlayRulesTests
{
    private static readonly ScreenRect Icon = new(940, 8, 980, 48);

    [Fact]
    public void ControlHeldNearTheIcon_ShowsTheIcon()
    {
        Assert.True(OverlayRules.IconVisible(new OverlayInput(true, true, false, false, false, false)));
    }

    [Fact]
    public void ControlReleasedWithThePanelClosed_HidesTheIcon()
    {
        Assert.False(OverlayRules.IconVisible(new OverlayInput(false, true, false, false, false, false)));
    }

    [Fact]
    public void ControlHeldFarFromTheIcon_HidesTheIcon()
    {
        Assert.False(OverlayRules.IconVisible(new OverlayInput(true, false, false, false, false, false)));
    }

    [Fact]
    public void OpenPanel_KeepsTheIconWithoutControl()
    {
        Assert.True(OverlayRules.IconVisible(new OverlayInput(false, false, true, false, false, false)));
    }

    [Fact]
    public void FirstRunHint_ShowsTheIconOnItsOwn()
    {
        Assert.True(OverlayRules.IconVisible(new OverlayInput(false, false, false, false, true, false)));
    }

    [Fact]
    public void CursorOnTheShownIcon_KeepsItAfterControlIsReleased()
    {
        Assert.True(OverlayRules.IconVisible(new OverlayInput(false, true, false, false, false, true)));
    }

    [Fact]
    public void SavedFloatingPreviewOnAConnectedScreen_KeepsItsPlaceAndSize()
    {
        Monitor[] monitors = [new("primary", new ScreenRect(0, 0, 1920, 1040), true)];

        WindowBounds bounds = OverlayRules.FloatingBounds(new WindowBounds(100, 200, 480, 270), monitors, 1, 8);

        Assert.Equal(new WindowBounds(100, 200, 480, 270), bounds);
    }

    [Fact]
    public void SavedFloatingPreviewOnARemovedScreen_ReturnsToThePrimaryCorner()
    {
        Monitor[] monitors = [new("primary", new ScreenRect(0, 0, 1920, 1040), true)];

        WindowBounds bounds = OverlayRules.FloatingBounds(new WindowBounds(2500, 200, 480, 270), monitors, 1, 8);

        Assert.Equal(new WindowBounds(1592, 852, 320, 180), bounds);
    }

    [Fact]
    public void FloatingPreviewWithoutSavedPlace_OpensInThePrimaryCornerAtTheScreenScale()
    {
        Monitor[] monitors = [new("primary", new ScreenRect(0, 0, 2880, 1680), true)];

        WindowBounds bounds = OverlayRules.FloatingBounds(null, monitors, 1.5, 12);

        Assert.Equal(new WindowBounds(2388, 1398, 320, 180), bounds);
    }

    [Fact]
    public void CursorWithinTheDistance_IsNearTheIcon()
    {
        Assert.True(OverlayRules.Near(Icon, 1000, 40, 64));
        Assert.False(OverlayRules.Near(Icon, 1100, 40, 64));
    }

    [Fact]
    public void IconOnTheTopEdge_EntersFromAbove()
    {
        Assert.Equal((0, -1), OverlayRules.EnterDirection(ScreenEdge.Top));
        Assert.Equal((1, 0), OverlayRules.EnterDirection(ScreenEdge.Right));
    }

    [Theory]
    [InlineData(100, 200, 113)]
    [InlineData(320, 320, 180)]
    [InlineData(900, 640, 360)]
    public void FloatingPreviewWidth_StaysBetweenTheLimitsIn16By9(int requested, int width, int height)
    {
        Assert.Equal((width, height), OverlayRules.PreviewSize(requested));
    }

    [Fact]
    public void DefaultPlacement_IsTheMiddleOfTheTopEdgeOfThePrimary()
    {
        var primary = new Monitor("primary", new ScreenRect(0, 0, 1920, 1040), true);

        EdgePlacement placement = EdgePlacement.Default(primary);

        Assert.Equal((940, 8), placement.Position([primary], 40, 8));
    }

    [Fact]
    public void DefaultHotkey_IsWindowsCtrlW()
    {
        Assert.Equal(new Hotkey(HotkeyModifiers.Windows | HotkeyModifiers.Control, 'W'), Hotkey.Parse(AppSettings.DefaultHotkey));
    }
}
