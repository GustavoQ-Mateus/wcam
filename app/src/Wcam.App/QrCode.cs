using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Wcam.App;

internal sealed class QrCode : Control
{
    private static readonly IPen ModulePen = new Pen(Brushes.Black, 1, lineCap: PenLineCap.Flat);
    private Pairing? _pairing;
    private static readonly TimeSpan RenewDuration = TimeSpan.FromMilliseconds(180);
    private Geometry? _geometry;
    private Pairing? _previous;
    private Geometry? _previousGeometry;
    private double _renewal = 1;

    public Pairing? Pairing
    {
        get => _pairing;
        set
        {
            if (value == _pairing)
            {
                return;
            }
            _previous = _pairing;
            _previousGeometry = _geometry;
            _pairing = value;
            _geometry = value is null ? null : Geometry.Parse(value.Path);
            if (_previous is null || value is null)
            {
                _renewal = 1;
                InvalidateVisual();
                return;
            }
            Motion.Run(this, RenewDuration, progress =>
            {
                _renewal = progress;
                InvalidateVisual();
            });
        }
    }

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Brushes.White, new Rect(Bounds.Size));
        if (_renewal < 1)
        {
            Draw(context, _previous, _previousGeometry, 1 - _renewal);
        }
        Draw(context, _pairing, _geometry, _renewal);
    }

    private void Draw(DrawingContext context, Pairing? pairing, Geometry? geometry, double opacity)
    {
        if (pairing is null || geometry is null || opacity <= 0)
        {
            return;
        }
        double scale = Math.Min(Bounds.Width, Bounds.Height) / pairing.Modules;
        using (context.PushOpacity(opacity))
        using (context.PushRenderOptions(new RenderOptions { EdgeMode = EdgeMode.Aliased }))
        using (context.PushTransform(Matrix.CreateScale(scale, scale)))
        {
            context.DrawGeometry(null, ModulePen, geometry);
        }
    }
}
