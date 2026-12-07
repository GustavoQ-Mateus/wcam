using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace Wcam.App;

public sealed partial class OverlayIconWindow : Window
{
    private const double EnterDistance = 16;
    private const int DragThreshold = 4;
    private static readonly TimeSpan EnterDuration = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan LeaveDuration = TimeSpan.FromMilliseconds(150);
    private static readonly TimeSpan SnapDuration = TimeSpan.FromMilliseconds(200);
    private PixelPoint? _pressedAt;
    private PixelPoint _pressedPosition;
    private int _motion;
    private double _presence;

    public OverlayIconWindow()
    {
        InitializeComponent();
        Chip.RenderTransform = new TranslateTransform();
        Chip.PointerPressed += OnPressed;
        Chip.PointerMoved += OnMoved;
        Chip.PointerReleased += OnReleased;
        Chip.PointerCaptureLost += (_, _) => _pressedAt = null;
    }

    internal event Action? Clicked;

    internal event Action<PixelPoint>? Dropped;

    internal bool Dragging { get; private set; }

    internal bool Shown { get; private set; }

    internal void Describe(StateMark mark, string name)
    {
        Indicator.Mark = mark;
        AutomationProperties.SetName(Chip, name);
    }

    internal void Enter(PixelPoint position, ScreenEdge edge)
    {
        if (Shown)
        {
            return;
        }
        Shown = true;
        Position = position;
        Show();
        OverlayNative.Prepare(this);
        Animate(edge, 1, EnterDuration, null);
    }

    internal void Leave(ScreenEdge edge)
    {
        if (!Shown)
        {
            return;
        }
        Shown = false;
        Animate(edge, 0, LeaveDuration, Hide);
    }

    internal void SlideTo(PixelPoint target)
    {
        PixelPoint start = Position;
        Motion.Run(Chip, SnapDuration, progress => Position = new PixelPoint(
            start.X + (int)Math.Round((target.X - start.X) * progress),
            start.Y + (int)Math.Round((target.Y - start.Y) * progress)));
    }

    private void Animate(ScreenEdge edge, double target, TimeSpan duration, Action? done)
    {
        (int x, int y) = OverlayRules.EnterDirection(edge);
        double start = _presence;
        int motion = ++_motion;
        Motion.Run(Chip, duration * Math.Abs(target - start), progress =>
        {
            if (motion != _motion)
            {
                return;
            }
            _presence = start + (target - start) * progress;
            Chip.Opacity = _presence;
            Place(x * EnterDistance * (1 - _presence), y * EnterDistance * (1 - _presence));
        }, () =>
        {
            if (motion == _motion)
            {
                done?.Invoke();
            }
        });
    }

    private void Place(double x, double y)
    {
        var transform = (TranslateTransform)Chip.RenderTransform!;
        transform.X = x;
        transform.Y = y;
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(Chip).Properties.IsLeftButtonPressed)
        {
            return;
        }
        _pressedAt = CursorPosition();
        _pressedPosition = Position;
        e.Pointer.Capture(Chip);
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (_pressedAt is not { } pressed)
        {
            return;
        }
        PixelPoint cursor = CursorPosition();
        bool far = Math.Abs(cursor.X - pressed.X) > DragThreshold || Math.Abs(cursor.Y - pressed.Y) > DragThreshold;
        if (!Dragging && (!far || !OverlayNative.ControlDown()))
        {
            return;
        }
        Dragging = true;
        Position = new PixelPoint(_pressedPosition.X + cursor.X - pressed.X, _pressedPosition.Y + cursor.Y - pressed.Y);
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_pressedAt is null)
        {
            return;
        }
        _pressedAt = null;
        e.Pointer.Capture(null);
        if (!Dragging)
        {
            Clicked?.Invoke();
            return;
        }
        Dragging = false;
        PixelSize size = PixelSize.FromSize(Bounds.Size, RenderScaling);
        Dropped?.Invoke(new PixelPoint(Position.X + size.Width / 2, Position.Y + size.Height / 2));
    }

    private static PixelPoint CursorPosition()
    {
        (int x, int y) = OverlayNative.Cursor();
        return new PixelPoint(x, y);
    }
}
