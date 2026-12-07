using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;

namespace Wcam.App;

public sealed partial class FloatingPreviewWindow : Window
{
    private static readonly TimeSpan EnterDuration = TimeSpan.FromMilliseconds(200);
    private PixelPoint? _pressedAt;
    private PixelPoint _startPosition;
    private double _startWidth;
    private bool _resizing;
    private bool _frozen;
    private bool _dimWhenPaused = true;

    public FloatingPreviewWindow()
    {
        InitializeComponent();
        CloseButton.Click += (_, _) => CloseRequested?.Invoke();
        Root.PointerPressed += (_, e) => Press(e, resizing: false);
        Grip.PointerPressed += (_, e) => Press(e, resizing: true);
        Root.PointerMoved += OnMoved;
        Root.PointerReleased += OnReleased;
        Root.PointerCaptureLost += (_, _) => _pressedAt = null;
    }

    internal event Action? CloseRequested;

    internal event Action<WindowBounds>? Moved;

    internal bool Shown { get; private set; }

    internal void ApplyTexts(Localization texts)
    {
        AutomationProperties.SetName(Root, texts.Text("app.floating_preview_label"));
        AutomationProperties.SetName(CloseButton, texts.Text("overlay.preview_close"));
    }

    internal void ShowRate(PreviewRate rate) => Preview.Rate = rate;

    internal void ShowDim(bool dimWhenPaused)
    {
        _dimWhenPaused = dimWhenPaused;
        Preview.Muted = PreviewVeil.Visible(_frozen, _dimWhenPaused);
    }

    internal void Render(OverlayView view)
    {
        Indicator.Mark = view.Mark;
        _frozen = view.Frozen;
        Preview.Muted = PreviewVeil.Visible(_frozen, _dimWhenPaused);
        CameraOffCover.IsVisible = view.ShowCameraOffCover;
    }

    internal void Enter(WindowBounds bounds)
    {
        Position = new PixelPoint(bounds.X, bounds.Y);
        Resize(bounds.Width);
        if (Shown)
        {
            return;
        }
        Shown = true;
        Show();
        OverlayNative.Prepare(this);
        Preview.Active = true;
        Motion.Run(Root, EnterDuration, progress => Root.Opacity = progress);
    }

    internal void Leave()
    {
        if (!Shown)
        {
            return;
        }
        Shown = false;
        Preview.Active = false;
        Root.Opacity = 0;
        Hide();
    }

    private void Resize(int width)
    {
        (int clamped, int height) = OverlayRules.PreviewSize(width);
        Width = clamped;
        Height = height;
    }

    private void Press(PointerPressedEventArgs e, bool resizing)
    {
        if (_pressedAt is not null || !e.GetCurrentPoint(Root).Properties.IsLeftButtonPressed)
        {
            return;
        }
        _pressedAt = CursorPosition();
        _startPosition = Position;
        _startWidth = Width;
        _resizing = resizing;
        e.Pointer.Capture(Root);
        e.Handled = true;
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (_pressedAt is not { } pressed)
        {
            return;
        }
        PixelPoint cursor = CursorPosition();
        if (_resizing)
        {
            Resize((int)Math.Round(_startWidth + (cursor.X - pressed.X) / RenderScaling));
            return;
        }
        Position = new PixelPoint(_startPosition.X + cursor.X - pressed.X, _startPosition.Y + cursor.Y - pressed.Y);
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_pressedAt is null)
        {
            return;
        }
        _pressedAt = null;
        e.Pointer.Capture(null);
        Moved?.Invoke(new WindowBounds(Position.X, Position.Y, (int)Math.Round(Width), (int)Math.Round(Height)));
    }

    private static PixelPoint CursorPosition()
    {
        (int x, int y) = OverlayNative.Cursor();
        return new PixelPoint(x, y);
    }
}
