using Wcam.VirtualCamera;

namespace Wcam.App;

internal readonly record struct FrameStep(FrameRead Read, FrameBuffer? Buffer, FrameFormat Format, TimeSpan Next);

internal sealed class FrameSource : IDisposable
{
    private readonly Func<PublishedFrameReader> _openReader;
    private readonly FrameBuffers _buffers = new();
    private PublishedFrameReader? _reader;

    public FrameSource(Func<PublishedFrameReader> openReader)
    {
        _openReader = openReader;
    }

    public FrameStep Read(PreviewRate rate)
    {
        _reader ??= _openReader();
        if (!_reader.TryReadFormat(out FrameFormat format))
        {
            return new FrameStep(FrameRead.Idle, null, default, PreviewRates.IdleInterval);
        }
        FrameBuffer buffer = _buffers.Rent(format.FrameSize);
        FrameRead read = _reader.ReadLatest(buffer.Span, format, rate.Stride(), out _);
        if (read == FrameRead.New)
        {
            return new FrameStep(read, buffer, format, PreviewRates.CheckInterval(format.FramesPerSecond));
        }
        _buffers.Return(buffer);
        TimeSpan next = read == FrameRead.Idle ? PreviewRates.IdleInterval : PreviewRates.CheckInterval(format.FramesPerSecond);
        return new FrameStep(read, null, format, next);
    }

    public void Dispose()
    {
        _reader?.Dispose();
        _reader = null;
        _buffers.Dispose();
    }
}
