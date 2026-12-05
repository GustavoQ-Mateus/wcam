using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Media;

namespace Wcam.App;

internal sealed class StateIndicator : Control
{
    public static readonly StyledProperty<StateMark> MarkProperty =
        AvaloniaProperty.Register<StateIndicator, StateMark>(nameof(Mark), StateMark.Waiting);

    private const double Size = 18;
    private const double DotSize = 12;
    private const double RingThickness = 2;
    private const double IconThickness = 2;
    private const double IconViewBox = 24;
    private static readonly IBrush LiveBrush = new SolidColorBrush(Color.Parse("#3ecf8e"));
    private static readonly IBrush FaintBrush = new SolidColorBrush(Color.Parse("#949494"));
    private static readonly IPen WaitingPen =
        new Pen(FaintBrush, RingThickness, new DashStyle(new AvaloniaList<double> { 1.4, 1.2 }, 0));
    private static readonly IPen FrozenPen = IconPen(Brushes.White);
    private static readonly IPen OffPen = IconPen(FaintBrush);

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
        var center = new Point(Size / 2, Size / 2);
        switch (Mark)
        {
            case StateMark.Live:
                context.DrawEllipse(LiveBrush, null, center, DotSize / 2, DotSize / 2);
                break;
            case StateMark.Frozen:
                DrawIcon(context, "LucideSnowflake", FrozenPen);
                break;
            case StateMark.Off:
                DrawIcon(context, "LucideVideoOff", OffPen);
                break;
            default:
                const double ringRadius = (DotSize - RingThickness) / 2;
                context.DrawEllipse(null, WaitingPen, center, ringRadius, ringRadius);
                break;
        }
    }

    private void DrawIcon(DrawingContext context, string key, IPen pen)
    {
        if (!this.TryFindResource(key, out object? resource) || resource is not Geometry icon)
        {
            return;
        }
        double scale = Size / IconViewBox;
        using (context.PushTransform(Matrix.CreateScale(scale, scale)))
        {
            context.DrawGeometry(null, pen, icon);
        }
    }

    private static Pen IconPen(IBrush brush) =>
        new(brush, IconThickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
}
