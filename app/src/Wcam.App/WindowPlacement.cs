using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

namespace Wcam.App;

internal static class WindowPlacement
{
    public static WindowBounds Capture(Window window) => new(
        window.Position.X,
        window.Position.Y,
        (int)Math.Round(window.Width),
        (int)Math.Round(window.Height));

    public static void Restore(Window window, WindowBounds? bounds)
    {
        if (bounds is null || !IsOnScreen(window, bounds))
        {
            return;
        }
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Position = new PixelPoint(bounds.X, bounds.Y);
        window.Width = Math.Max(bounds.Width, window.MinWidth);
        window.Height = Math.Max(bounds.Height, window.MinHeight);
    }

    private static bool IsOnScreen(Window window, WindowBounds bounds)
    {
        var center = new PixelPoint(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        return window.Screens.All.Any(screen => screen.WorkingArea.Contains(center));
    }
}
