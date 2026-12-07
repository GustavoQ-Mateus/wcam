using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using SkiaSharp;
using Wcam.VirtualCamera;

namespace Wcam.App;

internal sealed class FramePreview : Control
{
    private readonly Func<PublishedFrameReader> _openReader;
    private readonly FrameBuffers _buffers = new();
    private readonly DispatcherTimer _timer;
    private PublishedFrameReader? _reader;
    private FrameFormat _format;
    private Nv12Frame? _frame;
    private bool _active;
    private bool _muted;
    private double _dimFrom;
    private DateTimeOffset _dimStart = DateTimeOffset.MinValue;
    private bool _dimTicking;
    private PreviewRate _rate = PreviewRate.Full;

    public FramePreview()
        : this(() => new PublishedFrameReader(AppPaths.FramesSection, TimeProvider.System))
    {
    }

    public FramePreview(Func<PublishedFrameReader> openReader)
    {
        _openReader = openReader;
        ClipToBounds = true;
        _timer = new DispatcherTimer(PreviewRates.IdleInterval, DispatcherPriority.Normal, (_, _) => ReadFrame());
    }

    public event Action<bool>? ShowingChanged;

    public bool Showing => _frame is not null;

    public PreviewRate Rate
    {
        get => _rate;
        set
        {
            _rate = value;
            Pace(_rate.Interval(_format.FramesPerSecond));
        }
    }

    public bool Muted
    {
        get => _muted;
        set
        {
            if (value == _muted)
            {
                return;
            }
            _dimFrom = CurrentDim();
            _dimStart = DateTimeOffset.UtcNow;
            _muted = value;
            InvalidateVisual();
            AnimateDim();
        }
    }

    public bool Active
    {
        get => _active;
        set
        {
            if (value == _active)
            {
                return;
            }
            _active = value;
            if (value)
            {
                ReadFrame();
                _timer.Start();
                return;
            }
            _timer.Stop();
            Stop();
        }
    }

    public override void Render(DrawingContext context)
    {
        Nv12Frame? frame = _frame;
        if (frame is null)
        {
            return;
        }
        context.Custom(new Nv12DrawOperation(new Rect(Bounds.Size), frame.Share(), (float)CurrentDim()));
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Active = false;
    }

    private void AnimateDim()
    {
        TopLevel? top = TopLevel.GetTopLevel(this);
        if (_dimTicking || top is null)
        {
            return;
        }
        _dimTicking = true;
        top.RequestAnimationFrame(_ =>
        {
            _dimTicking = false;
            InvalidateVisual();
            if (Dimming)
            {
                AnimateDim();
            }
        });
    }

    private void ReadFrame()
    {
        _reader ??= _openReader();
        if (!_reader.TryReadFormat(out FrameFormat format))
        {
            Pace(PreviewRates.IdleInterval);
            Show(null);
            return;
        }
        _format = format;
        FrameBuffer buffer = _buffers.Rent(format.FrameSize);
        FrameRead read = _reader.ReadLatest(buffer.Span, format, Rate.Stride(), out _);
        if (read != FrameRead.New)
        {
            _buffers.Return(buffer);
        }
        if (read == FrameRead.Idle)
        {
            Pace(PreviewRates.IdleInterval);
            Show(null);
            return;
        }
        Pace(_rate.Interval(format.FramesPerSecond));
        if (read == FrameRead.New)
        {
            Show(Nv12Frame.Wrap(buffer, format.Width, format.Height));
        }
    }

    private void Pace(TimeSpan interval)
    {
        if (_timer.Interval != interval)
        {
            _timer.Interval = interval;
        }
    }

    private void Show(Nv12Frame? frame)
    {
        if (frame is null && _frame is null)
        {
            return;
        }
        bool wasShowing = Showing;
        _frame?.Release();
        _frame = frame;
        InvalidateVisual();
        if (wasShowing != Showing)
        {
            ShowingChanged?.Invoke(Showing);
        }
    }

    private void Stop()
    {
        Show(null);
        _reader?.Dispose();
        _reader = null;
        _format = default;
        _buffers.Dispose();
    }

    private bool Dimming => DateTimeOffset.UtcNow - _dimStart < Motion.Dim;

    private double CurrentDim()
    {
        double target = _muted ? 1 : 0;
        if (Motion.Reduced)
        {
            return target;
        }
        double progress = (DateTimeOffset.UtcNow - _dimStart) / Motion.Dim;
        return _dimFrom + (target - _dimFrom) * Motion.Ease(progress);
    }

    private sealed class Nv12DrawOperation(Rect bounds, Nv12Frame frame, float dim) : ICustomDrawOperation
    {
        public Rect Bounds { get; } = bounds;

        public bool HitTest(Point p) => false;

        public bool Equals(ICustomDrawOperation? other) => false;

        public void Render(ImmediateDrawingContext context)
        {
            ISkiaSharpApiLeaseFeature? feature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (feature is null)
            {
                return;
            }
            using ISkiaSharpApiLease lease = feature.Lease();
            frame.Draw(lease.SkCanvas, Bounds, dim);
        }

        public void Dispose() => frame.Release();
    }
}

internal sealed class Nv12Frame
{
    private const string Shader = """
        uniform shader luma;
        uniform shader chroma;
        uniform float dim;

        half4 main(float2 position) {
            float y = (luma.eval(position).r - 0.0627451) * 1.1643836;
            half2 uv = chroma.eval(position * 0.5).rg;
            float u = (uv.r - 0.5019608) * 1.1383929;
            float v = (uv.g - 0.5019608) * 1.1383929;
            float red = y + 1.5748 * v;
            float green = y - 0.1873 * u - 0.4681 * v;
            float blue = y + 1.8556 * u;
            half3 color = saturate(half3(red, green, blue));
            half gray = dot(color, half3(0.2126, 0.7152, 0.0722));
            color = mix(half3(gray), color, 1.0 - 0.4 * dim) * (1.0 - 0.15 * dim);
            return half4(color, 1.0);
        }
        """;

    private static readonly Lazy<SKRuntimeShaderBuilder> Builder = new(() =>
        new SKRuntimeShaderBuilder(
            SKRuntimeEffect.CreateShader(Shader, out string errors) ?? throw new InvalidOperationException(errors)));

    private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear);
    private readonly SKImage _luma;
    private readonly SKImage _chroma;
    private int _references = 1;

    private Nv12Frame(SKImage luma, SKImage chroma, int width, int height)
    {
        _luma = luma;
        _chroma = chroma;
        Width = width;
        Height = height;
    }

    public int Width { get; }

    public int Height { get; }

    public static unsafe Nv12Frame Wrap(FrameBuffer buffer, int width, int height)
    {
        var lumaInfo = new SKImageInfo(width, height, SKColorType.Gray8, SKAlphaType.Opaque);
        var chromaInfo = new SKImageInfo(width / 2, height / 2, SKColorType.Rg88, SKAlphaType.Opaque);
        buffer.LendToImages();
        using var lumaPixels = new SKPixmap(lumaInfo, (IntPtr)buffer.Pointer, width);
        using var chromaPixels = new SKPixmap(chromaInfo, (IntPtr)(buffer.Pointer + width * height), width);
        SKImage luma = SKImage.FromPixels(lumaPixels, ReleasePixels, buffer);
        SKImage chroma = SKImage.FromPixels(chromaPixels, ReleasePixels, buffer);
        return new Nv12Frame(luma, chroma, width, height);
    }

    public Nv12Frame Share()
    {
        Interlocked.Increment(ref _references);
        return this;
    }

    public void Release()
    {
        if (Interlocked.Decrement(ref _references) != 0)
        {
            return;
        }
        _luma.Dispose();
        _chroma.Dispose();
    }

    public void Draw(SKCanvas canvas, Rect bounds, float dim)
    {
        float scale = (float)Math.Max(bounds.Width / Width, bounds.Height / Height);
        float left = (float)(bounds.Width - Width * scale) / 2;
        float top = (float)(bounds.Height - Height * scale) / 2;
        using SKShader luma = _luma.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, Sampling);
        using SKShader chroma = _chroma.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, Sampling);
        SKRuntimeShaderBuilder builder = Builder.Value;
        builder.Children["luma"] = luma;
        builder.Children["chroma"] = chroma;
        builder.Uniforms["dim"] = dim;
        using SKShader shader = builder.Build();
        using var paint = new SKPaint { Shader = shader };
        canvas.Save();
        canvas.ClipRect(new SKRect(0, 0, (float)bounds.Width, (float)bounds.Height));
        canvas.Translate(left, top);
        canvas.Scale(scale);
        canvas.DrawRect(new SKRect(0, 0, Width, Height), paint);
        canvas.Restore();
    }

    private static void ReleasePixels(IntPtr pixels, object context) => ((FrameBuffer)context).ImageReleased();
}
