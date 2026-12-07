using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Wcam.App;

internal sealed class StateIndicator : Control
{
    public static readonly StyledProperty<StateMark> MarkProperty =
        AvaloniaProperty.Register<StateIndicator, StateMark>(nameof(Mark), StateMark.Waiting);

    private const double Size = 24;
    private const double IconInset = 1;
    private const double IconThickness = 2;
    private const double IconViewBox = 24;
    private const double WaveSeconds = 1.8;
    private const double InnerWaveDelaySeconds = 0.25;
    private const double WaveLowest = 0.3;
    private const double TurnSeconds = 8;
    private static readonly IBrush LiveBrush = new SolidColorBrush(Color.Parse("#3ecf8e"));
    private static readonly IBrush FaintBrush = new SolidColorBrush(Color.Parse("#949494"));
    private static readonly IBrush MutedBrush = new SolidColorBrush(Color.Parse("#b4b4b4"));
    private readonly DateTimeOffset _start = DateTimeOffset.UtcNow;
    private bool _ticking;

    static StateIndicator()
    {
        AffectsRender<StateIndicator>(MarkProperty);
    }

    public StateIndicator()
    {
        Width = Size;
        Height = Size;
    }

    public StateMark Mark
    {
        get => GetValue(MarkProperty);
        set => SetValue(MarkProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        double seconds = Motion.Reduced ? 0 : (DateTimeOffset.UtcNow - _start).TotalSeconds;
        switch (Mark)
        {
            case StateMark.Live:
                DrawIcon(context, "LucideRadioCenter", LiveBrush, 1, 0);
                DrawIcon(context, "LucideRadioInner", LiveBrush, Wave(seconds - InnerWaveDelaySeconds), 0);
                DrawIcon(context, "LucideRadioOuter", LiveBrush, Wave(seconds), 0);
                break;
            case StateMark.Frozen:
                DrawIcon(context, "LucideCirclePause", Brushes.White, 1, 0);
                break;
            case StateMark.Off:
                DrawIcon(context, "LucideCircleSlash", FaintBrush, 1, 0);
                break;
            case StateMark.Confirming:
                DrawIcon(context, "LucideShieldCheck", MutedBrush, 1, 0);
                break;
            default:
                DrawIcon(context, "LucideCircleDashed", FaintBrush, 1, seconds / TurnSeconds * 360);
                break;
        }
        Tick();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty)
        {
            InvalidateVisual();
        }
    }

    private void Tick()
    {
        if (_ticking || Motion.Reduced || Mark is StateMark.Frozen or StateMark.Off or StateMark.Confirming || !IsEffectivelyVisible)
        {
            return;
        }
        TopLevel? top = TopLevel.GetTopLevel(this);
        if (top is null)
        {
            return;
        }
        _ticking = true;
        top.RequestAnimationFrame(_ =>
        {
            _ticking = false;
            InvalidateVisual();
        });
    }

    private void DrawIcon(DrawingContext context, string key, IBrush brush, double opacity, double degrees)
    {
        if (!this.TryFindResource(key, out object? resource) || resource is not Geometry icon)
        {
            return;
        }
        double side = Math.Min(Bounds.Width, Bounds.Height);
        double iconSize = side - 2 * IconInset;
        double scale = iconSize / IconViewBox;
        double offset = IconInset;
        const double center = IconViewBox / 2;
        Matrix transform = Matrix.CreateTranslation(-center, -center)
            * Matrix.CreateRotation(degrees * Math.PI / 180)
            * Matrix.CreateTranslation(center, center)
            * Matrix.CreateScale(scale, scale)
            * Matrix.CreateTranslation(offset, offset);
        var pen = new Pen(brush, IconThickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        using (context.PushOpacity(opacity))
        using (context.PushTransform(transform))
        {
            context.DrawGeometry(null, pen, icon);
        }
    }

    private static double Wave(double seconds)
    {
        if (seconds <= 0)
        {
            return 1;
        }
        double phase = (1 - Math.Cos(seconds / WaveSeconds * 2 * Math.PI)) / 2;
        return 1 - (1 - WaveLowest) * phase;
    }
}
