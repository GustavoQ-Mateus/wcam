using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Wcam.App;

internal sealed class TrayController : IDisposable
{
    private const int IconSize = 32;
    private const double Dpi = 96;
    private readonly Localization _texts;
    private readonly TrayIcon _icon;
    private IReadOnlyList<MenuEntry> _entries = [];
    private TrayState? _state;

    public TrayController(Application application, Localization texts)
    {
        _texts = texts;
        _icon = new TrayIcon { Menu = new NativeMenu() };
        _icon.Clicked += (_, _) => Selected?.Invoke(TrayAction.OpenConsole);
        TrayIcon.SetIcons(application, [_icon]);
    }

    public event Action<TrayAction>? Selected;

    public void Show(AgentLifecycle lifecycle, AgentStatus status, TrayPreferences preferences)
    {
        (TrayState state, string textKey) = TrayMenu.State(lifecycle, status);
        _icon.ToolTipText = _texts.Text("tray.tooltip", "state", _texts.Text(textKey));
        if (state != _state)
        {
            _state = state;
            _icon.Icon = new WindowIcon(Paint(state));
        }
        IReadOnlyList<MenuEntry> entries = TrayMenu.Entries(lifecycle, status, preferences)
            .Where(entry => entry.Action != TrayAction.ToggleOverlay)
            .ToList();
        if (entries.SequenceEqual(_entries))
        {
            return;
        }
        _entries = entries;
        _icon.Menu = BuildMenu(entries);
    }

    public void Dispose() => _icon.Dispose();

    private NativeMenu BuildMenu(IReadOnlyList<MenuEntry> entries)
    {
        var menu = new NativeMenu();
        foreach (MenuEntry entry in entries)
        {
            if (entry.Action == TrayAction.Separator)
            {
                menu.Add(new NativeMenuItemSeparator());
                continue;
            }
            var item = new NativeMenuItem(_texts.Text(entry.TextKey))
            {
                IsEnabled = entry.Enabled && entry.Action != TrayAction.None,
                ToggleType = entry.Checked ? MenuItemToggleType.CheckBox : MenuItemToggleType.None,
                IsChecked = entry.Checked,
            };
            TrayAction action = entry.Action;
            item.Click += (_, _) => Selected?.Invoke(action);
            menu.Add(item);
        }
        return menu;
    }

    private static unsafe WriteableBitmap Paint(TrayState state)
    {
        uint[] pixels = IconPainter.Paint(state, IconSize);
        var bitmap = new WriteableBitmap(
            new PixelSize(IconSize, IconSize), new Vector(Dpi, Dpi), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using ILockedFramebuffer buffer = bitmap.Lock();
        for (int row = 0; row < IconSize; row++)
        {
            new ReadOnlySpan<uint>(pixels, row * IconSize, IconSize)
                .CopyTo(new Span<uint>((byte*)buffer.Address + row * buffer.RowBytes, IconSize));
        }
        return bitmap;
    }
}
