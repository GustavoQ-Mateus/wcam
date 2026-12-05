using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Wcam.App;

internal sealed class QrCode : Control
{
    private static readonly IPen ModulePen = new Pen(Brushes.Black, 1, lineCap: PenLineCap.Flat);
    private Pairing? _pairing;
    private Geometry? _geometry;

    public Pairing? Pairing
    {
        get => _pairing;
        set
        {
            if (value == _pairing)
            {
                return;
            }
            _pairing = value;
            _geometry = value is null ? null : Geometry.Parse(value.Path);
            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Brushes.White, new Rect(Bounds.Size));
        if (_pairing is null || _geometry is null)
        {
            return;
        }
        double scale = Math.Min(Bounds.Width, Bounds.Height) / _pairing.Modules;
        using (context.PushRenderOptions(new RenderOptions { EdgeMode = EdgeMode.Aliased }))
        using (context.PushTransform(Matrix.CreateScale(scale, scale)))
        {
            context.DrawGeometry(null, ModulePen, _geometry);
        }
    }
}
