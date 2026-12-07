namespace Wcam.App;

internal enum TrayBadge
{
    Live,
    Paused,
    Off,
    Waiting,
}

internal enum TrayAction
{
    Separator,
    OpenWindow,
    ToggleOverlay,
    ToggleStartWithWindows,
    Quit,
}

internal enum AgentLifecycle
{
    Starting,
    Running,
    Restarting,
    Stopped,
    NoNetwork,
    PortBusy,
}

internal sealed record MenuEntry(string TextKey, TrayAction Action, bool? Checked = null)
{
    public static readonly MenuEntry Separator = new(string.Empty, TrayAction.Separator);
}

internal sealed record TrayPreferences(bool OverlayVisible, bool StartWithWindows);

internal static class TrayMenu
{
    public static IReadOnlyList<MenuEntry> Entries(TrayPreferences preferences) =>
    [
        new("app.open_window", TrayAction.OpenWindow),
        new("tray.show_overlay", TrayAction.ToggleOverlay, preferences.OverlayVisible),
        new("tray.start_with_windows", TrayAction.ToggleStartWithWindows, preferences.StartWithWindows),
        MenuEntry.Separator,
        new("tray.quit", TrayAction.Quit),
    ];

    public static TrayBadge Badge(StateMark mark) => mark switch
    {
        StateMark.Live => TrayBadge.Live,
        StateMark.Frozen => TrayBadge.Paused,
        StateMark.Off => TrayBadge.Off,
        _ => TrayBadge.Waiting,
    };
}
