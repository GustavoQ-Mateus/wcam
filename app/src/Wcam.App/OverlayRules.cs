namespace Wcam.App;

internal readonly record struct OverlayInput(
    bool ControlDown,
    bool CursorNear,
    bool PanelOpen,
    bool Dragging,
    bool ShowingHint,
    bool Hovered);

internal static class OverlayRules
{
    public const int MinimumPreviewWidth = 200;
    public const int MaximumPreviewWidth = 640;
    public const int DefaultPreviewWidth = 320;
    private const double PreviewAspect = 9.0 / 16.0;

    public static bool IconVisible(OverlayInput input) =>
        input.PanelOpen || input.Dragging || input.ShowingHint || input.Hovered || (input.ControlDown && input.CursorNear);

    public static bool Near(ScreenRect icon, int x, int y, int distance) =>
        x >= icon.Left - distance && x < icon.Right + distance && y >= icon.Top - distance && y < icon.Bottom + distance;

    public static (int X, int Y) EnterDirection(ScreenEdge edge) => edge switch
    {
        ScreenEdge.Left => (-1, 0),
        ScreenEdge.Right => (1, 0),
        ScreenEdge.Top => (0, -1),
        _ => (0, 1),
    };

    public static WindowBounds FloatingBounds(WindowBounds? saved, IReadOnlyList<Monitor> monitors, double scaling, int inset)
    {
        if (saved is not null && monitors.Any(monitor => monitor.WorkArea.Contains(saved.X, saved.Y)))
        {
            (int width, int height) = PreviewSize(saved.Width);
            return saved with { Width = width, Height = height };
        }
        Monitor primary = monitors.FirstOrDefault(monitor => monitor.IsPrimary) ?? monitors[0];
        (int defaultWidth, int defaultHeight) = PreviewSize(DefaultPreviewWidth);
        int right = primary.WorkArea.Right - inset - (int)Math.Round(defaultWidth * scaling);
        int bottom = primary.WorkArea.Bottom - inset - (int)Math.Round(defaultHeight * scaling);
        return new WindowBounds(right, bottom, defaultWidth, defaultHeight);
    }

    public static (int Width, int Height) PreviewSize(int width)
    {
        int clamped = Math.Clamp(width, MinimumPreviewWidth, MaximumPreviewWidth);
        return (clamped, (int)Math.Round(clamped * PreviewAspect, MidpointRounding.AwayFromZero));
    }
}
