using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using Avalonia.Threading;

namespace Wcam.App;

internal sealed class OverlayController : IDisposable
{
    private const int Inset = 8;
    private const int IconSize = 40;
    private const int PanelGap = 8;
    private const int TrayMargin = 12;
    private const int NearDistance = 48;
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(33);
    private static readonly TimeSpan HintDuration = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan ReopenGuard = TimeSpan.FromMilliseconds(300);
    private readonly Localization _texts;
    private readonly Func<AppSettings> _settings;
    private readonly Action<AppSettings> _save;
    private readonly PairingKeeper _pairing;
    private readonly OverlayIconWindow _icon = new();
    private readonly OverlayPanelWindow _panel = new();
    private readonly OverlayPanelWindow _trayPanel = new();
    private readonly FloatingPreviewWindow _floating = new();
    private readonly HotkeyWindow _hotkeys = new();
    private readonly CaptureShield _shield = new(OverlayNative.HideFromCapture);
    private readonly DispatcherTimer _poll;
    private readonly DispatcherTimer _hintTimer;
    private OverlayView? _view;
    private DateTimeOffset? _pairingExpiresAt;
    private long _qrSecond;
    private DateTimeOffset? _startedAt;
    private bool _hotkeyRegistered;
    private bool _hint;

    public OverlayController(
        Localization texts,
        Func<AppSettings> settings,
        Action<AppSettings> save,
        PairingKeeper pairing)
    {
        _texts = texts;
        _pairing = pairing;
        _pairing.Changed += ShowPairing;
        _settings = settings;
        _save = save;
        _panel.ApplyTexts(texts, fromTray: false);
        _trayPanel.ApplyTexts(texts, fromTray: true);
        _floating.ApplyTexts(texts);
        _icon.Clicked += () => TogglePanel();
        _icon.Dropped += OnDropped;
        _panel.Selected += action => OnSelected(action, _panel);
        _trayPanel.Selected += action => OnSelected(action, _trayPanel);
        _floating.CloseRequested += () => SetFloating(false);
        _floating.Moved += bounds => _save(_settings() with { FloatingPreview = bounds });
        _hotkeys.Pressed += () => TogglePanel();
        _hotkeyRegistered = Hotkey.Parse(settings().Hotkey) is { } hotkey && _hotkeys.Register(hotkey);
        _poll = new DispatcherTimer(PollInterval, DispatcherPriority.Input, (_, _) => Poll());
        _hintTimer = new DispatcherTimer { Interval = HintDuration };
        _hintTimer.Tick += (_, _) => EndHint();
        ShowRate(settings().PreviewRate);
        ShowDim(settings().DimPausedPreview);
        Shield(_icon);
        Shield(_panel);
        Shield(_trayPanel);
        Shield(_floating);
        _shield.Set(settings().HideFromCapture);
    }

    public event Action<OverlayAction>? Selected;

    public string HotkeyText => Hotkey.Parse(_settings().Hotkey)?.Text() ?? _settings().Hotkey;

    public bool HotkeyRegistered => _hotkeyRegistered;

    public PreviewRate PreviewRate => _settings().PreviewRate;

    public bool HideFromCapture => _settings().HideFromCapture;

    public bool DimPausedPreview => _settings().DimPausedPreview;

    public void Start()
    {
        _poll.Start();
        AppSettings settings = _settings();
        if (settings.FloatingPreviewVisible)
        {
            _floating.Enter(FloatingBounds());
        }
        if (settings.OverlayVisible && !settings.OverlayHintShown)
        {
            _hint = true;
            OpenPanel(hint: true);
            _hintTimer.Start();
        }
    }

    public void Render(ScreenState state, AgentStatus status)
    {
        _view = OverlayView.From(state, status);
        _pairingExpiresAt = status.PairingExpiresAt;
        _startedAt = status.SessionStartedAt;
        string name = $"{_texts.Text("app.overlay_open")}, {_texts.Text(_view.TitleKey)}";
        _icon.Describe(_view.Mark, name);
        bool floating = _settings().FloatingPreviewVisible;
        _panel.Render(_view, Subtitle(), floating, HotkeyHint());
        _trayPanel.Render(_view, Subtitle(), floating, HotkeyHint());
        _floating.Render(_view);
    }

    public void ToggleTrayPanel()
    {
        if (_trayPanel.Shown)
        {
            _trayPanel.Leave();
            return;
        }
        if (DateTimeOffset.UtcNow - _trayPanel.ClosedAt < ReopenGuard)
        {
            return;
        }
        PlaceTrayPanel();
    }

    private void PlaceTrayPanel()
    {
        (int x, int y) = OverlayNative.Cursor();
        Screen? screen = _icon.Screens.ScreenFromPoint(new PixelPoint(x, y)) ?? _icon.Screens.Primary;
        if (screen is null)
        {
            return;
        }
        Size size = _trayPanel.Measure(hint: false);
        PixelRect area = screen.WorkingArea;
        int margin = Pixels(TrayMargin, screen.Scaling);
        var position = new PixelPoint(
            area.Right - margin - Pixels(size.Width, screen.Scaling),
            area.Bottom - margin - Pixels(size.Height, screen.Scaling));
        _trayPanel.Enter(position, ScreenEdge.Bottom);
    }

    public void SetVisible(bool visible)
    {
        if (visible)
        {
            return;
        }
        EndHint();
        _panel.Leave();
        if (Placement() is { } placement)
        {
            _icon.Leave(placement.Edge);
        }
    }

    public bool ChangeHotkey(Hotkey hotkey)
    {
        if (!_hotkeys.Register(hotkey))
        {
            _hotkeyRegistered = Hotkey.Parse(_settings().Hotkey) is { } previous && _hotkeys.Register(previous);
            return false;
        }
        _hotkeyRegistered = true;
        _save(_settings() with { Hotkey = hotkey.Text() });
        RenderAgain();
        return true;
    }

    public void ChangePreviewRate(PreviewRate rate)
    {
        _save(_settings() with { PreviewRate = rate });
        ShowRate(rate);
    }

    public void ChangeDimPausedPreview(bool dimWhenPaused)
    {
        _save(_settings() with { DimPausedPreview = dimWhenPaused });
        ShowDim(dimWhenPaused);
    }

    public void ChangeHideFromCapture(bool hidden)
    {
        _save(_settings() with { HideFromCapture = hidden });
        _shield.Set(hidden);
    }

    public void Dispose()
    {
        _poll.Stop();
        _hintTimer.Stop();
        _hotkeys.Dispose();
        _icon.Close();
        _panel.Close();
        _trayPanel.Close();
        _floating.Close();
    }

    private void Poll()
    {
        KeepQr();
        if (_panel.Shown && _view?.ShowElapsed == true)
        {
            _panel.ShowSubtitle(Subtitle());
        }
        if (_trayPanel.Shown && _view?.ShowElapsed == true)
        {
            _trayPanel.ShowSubtitle(Subtitle());
        }
        if (Placement() is not { } placement)
        {
            return;
        }
        (int x, int y) = OverlayNative.Cursor();
        ScreenRect icon = IconRect(placement);
        int near = Pixels(NearDistance, Scaling(placement));
        var input = new OverlayInput(
            OverlayNative.ControlDown(),
            OverlayRules.Near(icon, x, y, near),
            _panel.Shown,
            _icon.Dragging,
            _hint,
            _icon.Shown && icon.Contains(x, y));
        bool visible = _settings().OverlayVisible && OverlayRules.IconVisible(input);
        if (visible && !_icon.Shown)
        {
            _icon.Enter(new PixelPoint(icon.Left, icon.Top), placement.Edge);
        }
        if (!visible && _icon.Shown)
        {
            _icon.Leave(placement.Edge);
        }
    }

    private void TogglePanel()
    {
        if (!_settings().OverlayVisible)
        {
            return;
        }
        if (_hint)
        {
            EndHint();
        }
        else if (_panel.Shown)
        {
            _panel.Leave();
            return;
        }
        OpenPanel(hint: false);
    }

    private void OpenPanel(bool hint)
    {
        if (Placement() is not { } placement)
        {
            return;
        }
        ScreenRect icon = IconRect(placement);
        if (!_icon.Shown)
        {
            _icon.Enter(new PixelPoint(icon.Left, icon.Top), placement.Edge);
        }
        double scaling = Scaling(placement);
        Size size = _panel.Measure(hint);
        (int x, int y) = PanelPlacement.Beside(
            Monitors(),
            icon.Left,
            icon.Top,
            icon.Width,
            Pixels(size.Width, scaling),
            Pixels(size.Height, scaling),
            Pixels(PanelGap, scaling));
        _panel.Enter(new PixelPoint(x, y), placement.Edge);
        RenderAgain();
    }

    private void EndHint()
    {
        if (!_hint)
        {
            return;
        }
        _hint = false;
        _hintTimer.Stop();
        _panel.Leave();
        _save(_settings() with { OverlayHintShown = true });
    }

    private void OnDropped(PixelPoint center)
    {
        EdgePlacement placement = EdgePlacement.Snap(Monitors(), center.X, center.Y);
        _save(_settings() with { OverlayPlacement = placement });
        ScreenRect icon = IconRect(placement);
        _icon.SlideTo(new PixelPoint(icon.Left, icon.Top));
        if (_panel.Shown)
        {
            _panel.Leave();
        }
    }

    private void OnSelected(OverlayAction action, OverlayPanelWindow source)
    {
        switch (action)
        {
            case OverlayAction.Close:
                source.Leave();
                return;
            case OverlayAction.FloatingPreview:
                SetFloating(!_settings().FloatingPreviewVisible);
                return;
            case OverlayAction.ShowCode:
                source.ShowQr(true);
                _qrSecond = 0;
                KeepQr();
                Replace(source);
                return;
            case OverlayAction.OpenWindow:
                source.Leave();
                break;
        }
        Selected?.Invoke(action);
    }

    private void KeepQr()
    {
        if (!_panel.ShowingQr && !_trayPanel.ShowingQr)
        {
            return;
        }
        DateTimeOffset now = DateTimeOffset.UtcNow;
        long second = now.ToUnixTimeSeconds();
        if (second == _qrSecond)
        {
            return;
        }
        _qrSecond = second;
        _pairing.Keep(_pairingExpiresAt, now);
        ShowPairing();
    }

    private void ShowPairing()
    {
        Pairing? pairing = _pairing.Current;
        string expires = pairing is null
            ? string.Empty
            : _texts.Text("console.pairing_expires", "seconds", pairing.SecondsLeft(DateTimeOffset.UtcNow).ToString(CultureInfo.CurrentCulture));
        _panel.ShowPairing(pairing, expires);
        _trayPanel.ShowPairing(pairing, expires);
    }

    private void Replace(OverlayPanelWindow source)
    {
        if (source == _trayPanel)
        {
            PlaceTrayPanel();
            return;
        }
        OpenPanel(hint: false);
    }

    private void SetFloating(bool visible)
    {
        _save(_settings() with { FloatingPreviewVisible = visible });
        if (visible)
        {
            _floating.Enter(FloatingBounds());
        }
        else
        {
            _floating.Leave();
        }
        RenderAgain();
    }

    private void ShowRate(PreviewRate rate)
    {
        _panel.ShowRate(rate);
        _trayPanel.ShowRate(rate);
        _floating.ShowRate(rate);
    }

    private void ShowDim(bool dimWhenPaused)
    {
        _panel.ShowDim(dimWhenPaused);
        _trayPanel.ShowDim(dimWhenPaused);
        _floating.ShowDim(dimWhenPaused);
    }

    private void RenderAgain()
    {
        if (_view is null)
        {
            return;
        }
        bool floating = _settings().FloatingPreviewVisible;
        _panel.Render(_view, Subtitle(), floating, HotkeyHint());
        _trayPanel.Render(_view, Subtitle(), floating, HotkeyHint());
    }

    private string Subtitle()
    {
        if (_view is null)
        {
            return string.Empty;
        }
        if (!_view.ShowElapsed || _startedAt is not { } started)
        {
            return _texts.Text(_view.TextKey);
        }
        return TimeText.ConnectedFor(DateTimeOffset.UtcNow - started, _texts, CultureInfo.CurrentCulture);
    }

    private string HotkeyHint() => _hotkeyRegistered
        ? _texts.Text("app.overlay_hint", "keys", HotkeyText)
        : _texts.Text("app.hotkey_taken");

    private WindowBounds FloatingBounds()
    {
        double scaling = _icon.Screens.Primary?.Scaling ?? 1;
        return OverlayRules.FloatingBounds(_settings().FloatingPreview, Monitors(), scaling, Pixels(Inset, scaling));
    }

    private EdgePlacement? Placement()
    {
        IReadOnlyList<Monitor> monitors = Monitors();
        if (monitors.Count == 0)
        {
            return null;
        }
        return _settings().OverlayPlacement ?? EdgePlacement.Default(monitors.First(monitor => monitor.IsPrimary));
    }

    private ScreenRect IconRect(EdgePlacement placement)
    {
        double scaling = Scaling(placement);
        int size = Pixels(IconSize, scaling);
        (int x, int y) = placement.Position(Monitors(), size, Pixels(Inset, scaling));
        return new ScreenRect(x, y, x + size, y + size);
    }

    private double Scaling(EdgePlacement placement) =>
        Screens().FirstOrDefault(screen => Id(screen) == placement.MonitorId)?.Scaling
        ?? _icon.Screens.Primary?.Scaling
        ?? 1;

    private IReadOnlyList<Monitor> Monitors()
    {
        IReadOnlyList<Screen> screens = Screens();
        bool anyPrimary = screens.Any(screen => screen.IsPrimary);
        return screens
            .Select((screen, index) => new Monitor(
                Id(screen),
                new ScreenRect(
                    screen.WorkingArea.X,
                    screen.WorkingArea.Y,
                    screen.WorkingArea.Right,
                    screen.WorkingArea.Bottom),
                screen.IsPrimary || (!anyPrimary && index == 0)))
            .ToList();
    }

    private IReadOnlyList<Screen> Screens() => _icon.Screens.All;

    private static string Id(Screen screen) => screen.DisplayName ?? screen.Bounds.ToString();

    private static int Pixels(double dips, double scaling) => (int)Math.Round(dips * scaling);

    private void Shield(Window window)
    {
        _shield.Add(() => OverlayNative.Handle(window));
        window.Opened += (_, _) => _shield.Apply(OverlayNative.Handle(window));
    }
}
