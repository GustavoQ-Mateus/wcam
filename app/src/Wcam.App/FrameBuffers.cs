using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace Wcam.App;

internal sealed unsafe class FrameBuffer
{
    private const int ImagesPerFrame = 2;
    private readonly FrameBuffers _owner;
    private int _images;

    public FrameBuffer(FrameBuffers owner, int size)
    {
        _owner = owner;
        Size = size;
        Pointer = (byte*)NativeMemory.AlignedAlloc((nuint)size, FrameBuffers.Alignment);
    }

    public byte* Pointer { get; }

    public int Size { get; }

    public Span<byte> Span => new(Pointer, Size);

    public void LendToImages() => Volatile.Write(ref _images, ImagesPerFrame);

    public void ImageReleased()
    {
        if (Interlocked.Decrement(ref _images) == 0)
        {
            _owner.Return(this);
        }
    }

    public void Return() => _owner.Return(this);

    public void Free() => NativeMemory.AlignedFree(Pointer);
}

internal sealed class FrameBuffers : IDisposable
{
    public const nuint Alignment = 64;
    private const int MaximumPooled = 4;
    private readonly ConcurrentQueue<FrameBuffer> _free = new();
    private int _size;

    public FrameBuffer Rent(int size)
    {
        if (size != Volatile.Read(ref _size))
        {
            Volatile.Write(ref _size, size);
            Drain();
        }
        return _free.TryDequeue(out FrameBuffer? buffer) ? buffer : new FrameBuffer(this, size);
    }

    public void Return(FrameBuffer buffer)
    {
        if (buffer.Size != Volatile.Read(ref _size) || _free.Count >= MaximumPooled)
        {
            buffer.Free();
            return;
        }
        _free.Enqueue(buffer);
    }

    public void Dispose()
    {
        Volatile.Write(ref _size, 0);
        Drain();
    }

    private void Drain()
    {
        while (_free.TryDequeue(out FrameBuffer? buffer))
        {
            buffer.Free();
        }
    }
}
