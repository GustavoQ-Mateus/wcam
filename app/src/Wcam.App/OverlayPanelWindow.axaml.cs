using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Wcam.App;

internal enum OverlayAction
{
    Close,
    Freeze,
    CameraOff,
    Back,
    Front,
    Videos,
    FloatingPreview,
    OpenWindow,
    ShowCode,
}

public sealed partial class OverlayPanelWindow : Window
{
    private const double ShortcutWidth = 300;
    private const double TrayWidth = 320;
    private const double EnterDistance = 8;
    private const double EnterScale = 0.97;
    private static readonly TimeSpan EnterDuration = TimeSpan.FromMilliseconds(220);
    private static readonly TimeSpan LeaveDuration = TimeSpan.FromMilliseconds(150);
    private Localization _texts = null!;
    private bool _codeStage;
    private bool _frozen;
    private bool _dimWhenPaused = true;
    private (int X, int Y) _direction;
    private int _motion;
    private double _presence;

    public OverlayPanelWindow()
    {
        InitializeComponent();
        Connect(CloseButton, OverlayAction.Close);
        Connect(PauseToggle, OverlayAction.Freeze);
        Connect(CameraToggle, OverlayAction.CameraOff);
        Connect(BackOption, OverlayAction.Back);
        Connect(FrontOption, OverlayAction.Front);
        Connect(VideosOption, OverlayAction.Videos);
        Connect(FloatingToggle, OverlayAction.FloatingPreview);
        Connect(OpenButton, OverlayAction.OpenWindow);
        Connect(ShowCodeButton, OverlayAction.ShowCode);
        KeyDown += (_, e) =>
        {
            if (FromTray && e.Key == Key.Escape)
            {
                e.Handled = true;
                Leave();
            }
        };
        Deactivated += (_, _) =>
        {
            if (FromTray)
            {
                Leave();
            }
        };
    }

    internal event Action<OverlayAction>? Selected;

    internal bool Shown { get; private set; }

    internal bool FromTray { get; private set; }

    internal DateTimeOffset ClosedAt { get; private set; } = DateTimeOffset.MinValue;

    internal void ApplyTexts(Localization texts, bool fromTray)
    {
        _texts = texts;
        FromTray = fromTray;
        Width = fromTray ? TrayWidth : ShortcutWidth;
        ShowActivated = fromTray;
        HotkeyHint.IsVisible = !fromTray;
        AutomationProperties.SetName(this, texts.Text(fromTray ? "app.name" : "overlay.panel"));
        AutomationProperties.SetName(CloseButton, texts.Text(fromTray ? "app.window_close" : "app.overlay_close"));
        ShowCodeText.Text = texts.Text("app.show_code");
        AutomationProperties.SetName(PreviewBox, texts.Text("console.preview_label"));
        CameraOffText.Text = texts.Text("app.preview_camera_off");
        BackText.Text = texts.Text("app.source_back_short");
        FrontText.Text = texts.Text("app.source_front_short");
        VideosText.Text = texts.Text("app.source_videos");
        AutomationProperties.SetName(SourceBar, texts.Text("app.source"));
        FloatingText.Text = texts.Text("app.floating_preview");
        OpenText.Text = texts.Text("app.open_window");
        FirstHint.Text = texts.Text("app.overlay_first_hint");
    }

    internal void Render(OverlayView view, string subtitle, bool floating, string hotkeyHint)
    {
        Indicator.Mark = view.Mark;
        TitleText.Text = _texts.Text(view.TitleKey);
        SubtitleText.Text = subtitle;
        PreviewBox.IsVisible = view.ShowControls;
        ImageControls.IsVisible = view.ShowControls;
        SourceBar.IsVisible = view.ShowControls;
        _codeStage = view.ShowCode;
        ShowCodeButton.IsVisible = view.ShowCode && !ShowingQr;
        QrBox.IsVisible = view.ShowCode && ShowingQr;
        FloatingToggle.IsVisible = view.ShowControls;
        _frozen = view.Frozen;
        Preview.Muted = PreviewVeil.Visible(_frozen, _dimWhenPaused);
        CameraOffCover.IsVisible = view.ShowCameraOffCover;
        PauseToggle.IsChecked = view.Frozen;
        PauseToggle.IsEnabled = view.CanFreeze;
        PauseText.Text = _texts.Text(view.PauseKey);
        PauseIcon.Data = IconGeometry(view.Frozen ? "LucidePlay" : "LucidePause");
        CameraToggle.IsChecked = view.CameraOff;
        CameraToggle.IsEnabled = view.CanTurnCameraOff;
        CameraText.Text = _texts.Text(view.CameraKey);
        CameraIcon.Data = IconGeometry(view.CameraOff ? "LucideVideo" : "LucideVideoOff");
        BackOption.IsChecked = view.Source == Source.Back;
        FrontOption.IsChecked = view.Source == Source.Front;
        VideosOption.IsChecked = view.Source == Source.Videos;
        BackOption.IsEnabled = view.CanChooseCamera;
        FrontOption.IsEnabled = view.CanChooseCamera;
        FloatingToggle.IsChecked = floating;
        HotkeyHint.Text = hotkeyHint;
        Preview.Active = Shown && view.ShowControls && !FirstHint.IsVisible;
    }

    internal bool ShowingQr { get; private set; }

    internal void ShowRate(PreviewRate rate) => Preview.Rate = rate;

    internal void ShowDim(bool dimWhenPaused)
    {
        _dimWhenPaused = dimWhenPaused;
        Preview.Muted = PreviewVeil.Visible(_frozen, _dimWhenPaused);
    }

    internal void ShowQr(bool showing)
    {
        ShowingQr = showing;
        ShowCodeButton.IsVisible = _codeStage && !showing;
        QrBox.IsVisible = _codeStage && showing;
    }

    internal void ShowPairing(Pairing? pairing, string expires)
    {
        Qr.Pairing = pairing;
        QrExpires.Text = expires;
    }

    internal void ShowSubtitle(string subtitle) => SubtitleText.Text = subtitle;

    internal Size Measure(bool hint)
    {
        FirstHint.IsVisible = hint;
        ControlsView.IsVisible = !hint;
        Card.Measure(new Size(Width, double.PositiveInfinity));
        return new Size(Width, Card.DesiredSize.Height);
    }

    internal void Enter(PixelPoint position, ScreenEdge edge)
    {
        Position = position;
        _direction = OverlayRules.EnterDirection(edge);
        Card.RenderTransformOrigin = Origin(edge);
        if (Shown)
        {
            return;
        }
        Shown = true;
        Show();
        OverlayNative.Prepare(this, activates: FromTray);
        Preview.Active = ControlsView.IsVisible && PreviewBox.IsVisible;
        if (FromTray)
        {
            Activate();
        }
        Animate(1, EnterDuration, null);
    }

    internal void Leave()
    {
        if (!Shown)
        {
            return;
        }
        ClosedAt = DateTimeOffset.UtcNow;
        Shown = false;
        ShowQr(false);
        Preview.Active = false;
        Animate(0, LeaveDuration, Hide);
    }

    private void Animate(double target, TimeSpan duration, Action? done)
    {
        double start = _presence;
        int motion = ++_motion;
        Motion.Run(Card, duration * Math.Abs(target - start), progress =>
        {
            if (motion == _motion)
            {
                Frame(start + (target - start) * progress);
            }
        }, () =>
        {
            if (motion == _motion)
            {
                done?.Invoke();
            }
        });
    }

    private void Frame(double progress)
    {
        _presence = progress;
        double scale = EnterScale + (1 - EnterScale) * progress;
        double offset = EnterDistance * (1 - progress);
        Card.Opacity = progress;
        Card.RenderTransform = new MatrixTransform(
            Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(_direction.X * offset, _direction.Y * offset));
    }

    private static RelativePoint Origin(ScreenEdge edge) => edge switch
    {
        ScreenEdge.Left => new RelativePoint(0, 0.5, RelativeUnit.Relative),
        ScreenEdge.Right => new RelativePoint(1, 0.5, RelativeUnit.Relative),
        ScreenEdge.Top => new RelativePoint(0.5, 0, RelativeUnit.Relative),
        _ => new RelativePoint(0.5, 1, RelativeUnit.Relative),
    };

    private void Connect(Button button, OverlayAction action) =>
        button.Click += (_, _) => Selected?.Invoke(action);

    private void Connect(RadioButton option, OverlayAction action) =>
        option.Click += (object? _, RoutedEventArgs _) => Selected?.Invoke(action);

    private Geometry IconGeometry(string key) => (Geometry)this.FindResource(key)!;
}
