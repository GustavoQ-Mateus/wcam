using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Media;

namespace Wcam.App;

internal sealed class StateIndicator : Control
{
    public static readonly StyledProperty<StateMark> MarkProperty =
        AvaloniaProperty.Register<StateIndicator, StateMark>(nameof(Mark), StateMark.Waiting);

    private const double Size = 12;
    private const double RingThickness = 2;
    private static readonly IBrush LiveBrush = new SolidColorBrush(Color.Parse("#3ecf8e"));
    private static readonly IBrush FrozenBrush = Brushes.White;
    private static readonly IBrush RingBrush = new SolidColorBrush(Color.Parse("#949494"));
    private static readonly IPen OffPen = new Pen(RingBrush, RingThickness);
    private static readonly IPen WaitingPen = new Pen(RingBrush, RingThickness, new DashStyle(new AvaloniaList<double> { 1.4, 1.2 }, 0));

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
        const double ringRadius = (Size - RingThickness) / 2;
        switch (Mark)
        {
            case StateMark.Live:
                context.DrawEllipse(LiveBrush, null, center, Size / 2, Size / 2);
                break;
            case StateMark.Frozen:
                context.FillRectangle(FrozenBrush, new Rect(0, 0, Size, Size));
                break;
            case StateMark.Off:
                context.DrawEllipse(null, OffPen, center, ringRadius, ringRadius);
                break;
            default:
                context.DrawEllipse(null, WaitingPen, center, ringRadius, ringRadius);
                break;
        }
    }
}
