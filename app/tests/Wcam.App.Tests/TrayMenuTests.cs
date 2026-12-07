namespace Wcam.App.Tests;

public class TrayMenuTests
{
    [Fact]
    public void Menu_HasOpenOverlayStartupSeparatorAndQuit()
    {
        IReadOnlyList<MenuEntry> entries = TrayMenu.Entries(new TrayPreferences(true, false));

        Assert.Equal(
            [TrayAction.OpenWindow, TrayAction.ToggleOverlay, TrayAction.ToggleStartWithWindows, TrayAction.Separator, TrayAction.Quit],
            entries.Select(entry => entry.Action));
    }

    [Fact]
    public void CheckableEntries_FollowThePreferences()
    {
        IReadOnlyList<MenuEntry> entries = TrayMenu.Entries(new TrayPreferences(false, true));

        Assert.False(entries.Single(entry => entry.Action == TrayAction.ToggleOverlay).Checked);
        Assert.True(entries.Single(entry => entry.Action == TrayAction.ToggleStartWithWindows).Checked);
        Assert.Null(entries.Single(entry => entry.Action == TrayAction.Quit).Checked);
    }

    [Fact]
    public void ScreenMarks_GiveTheFourTrayBadges()
    {
        StateMark[] marks = [StateMark.Live, StateMark.Frozen, StateMark.Off, StateMark.Waiting, StateMark.Confirming];

        TrayBadge[] badges = marks.Select(TrayMenu.Badge).ToArray();

        Assert.Equal([TrayBadge.Live, TrayBadge.Paused, TrayBadge.Off, TrayBadge.Waiting, TrayBadge.Waiting], badges);
    }
}

public class IconPainterTests
{
    private const int Size = 46;
    private const int BadgeCenter = 38;
    private const int BadgeRim = 45;

    [Fact]
    public void LiveBadge_IsAFilledGreenCircle()
    {
        uint[] pixels = IconPainter.Paint(TrayBadge.Live, Size);

        Assert.Equal(IconPainter.Data, At(pixels, BadgeCenter, BadgeCenter));
        Assert.Equal(0u, At(pixels, BadgeRim, BadgeRim) >> 24);
    }

    [Fact]
    public void PausedBadge_IsAWhiteSquareThatFillsTheCorner()
    {
        uint[] pixels = IconPainter.Paint(TrayBadge.Paused, Size);

        Assert.Equal(IconPainter.Ink, At(pixels, BadgeCenter, BadgeCenter));
        Assert.Equal(IconPainter.Ink, At(pixels, BadgeCenter + 5, BadgeCenter + 5));
    }

    [Fact]
    public void OffBadge_IsAFilledGrayCircle()
    {
        uint[] pixels = IconPainter.Paint(TrayBadge.Off, Size);

        Assert.Equal(IconPainter.Faint, At(pixels, BadgeCenter, BadgeCenter));
    }

    [Fact]
    public void WaitingBadge_IsARingWithAnEmptyCenter()
    {
        uint[] pixels = IconPainter.Paint(TrayBadge.Waiting, Size);

        Assert.Equal(0u, At(pixels, BadgeCenter, BadgeCenter) >> 24);
        Assert.Contains(IconPainter.Faint, Enumerable.Range(0, 16).Select(step => RingPixel(pixels, step)));
    }

    [Fact]
    public void Mark_HasTheWhiteRingOnTheRaisedSquare()
    {
        uint[] pixels = IconPainter.Paint(TrayBadge.Live, Size);

        Assert.Equal(IconPainter.Raised, At(pixels, 18, 18));
        Assert.Equal(IconPainter.Ink, At(pixels, 18 + 8, 18));
    }

    private static uint RingPixel(uint[] pixels, int step)
    {
        double angle = (step + 0.5) * Math.PI / 8;
        int x = BadgeCenter + (int)Math.Round(Math.Cos(angle) * 6);
        int y = BadgeCenter + (int)Math.Round(Math.Sin(angle) * 6);
        return At(pixels, x, y);
    }

    private static uint At(uint[] pixels, int x, int y) => pixels[y * Size + x];
}
