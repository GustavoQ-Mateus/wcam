using System.IO.MemoryMappedFiles;
using Wcam.VirtualCamera;

namespace Wcam.App.Tests;

public unsafe class PublishedFrameReaderTests : IDisposable
{
    private static readonly FrameFormat Format = FrameFormat.Default;

    private readonly string _name = $@"Local\WCamFrames.Tests.{Guid.NewGuid()}";
    private readonly MemoryMappedFile _file;
    private readonly MemoryMappedViewAccessor _view;
    private readonly FrameChannel _writer;
    private readonly byte[] _frame = new byte[Format.FrameSize];

    public PublishedFrameReaderTests()
    {
        _file = MemoryMappedFile.CreateNew(_name, FrameChannel.Capacity);
        _view = _file.CreateViewAccessor();
        byte* pointer = null;
        _view.SafeMemoryMappedViewHandle.AcquirePointer(ref pointer);
        _writer = new FrameChannel(pointer + _view.PointerOffset);
        _writer.InitializeHeader(Format);
    }

    [Fact]
    public void PublishedFrame_IsReadAsNew()
    {
        using var reader = new PublishedFrameReader(_name, TimeProvider.System);
        _frame[0] = 42;
        _writer.Publish(_frame, DateTime.UtcNow.Ticks);
        var destination = new byte[Format.FrameSize];

        Assert.True(reader.TryReadFormat(out FrameFormat format));
        Assert.Equal(FrameRead.New, reader.ReadLatest(destination, format, 1, out ulong index));
        Assert.Equal(1UL, index);
        Assert.Equal(42, destination[0]);
    }

    [Fact]
    public void SameFrameTwice_IsReadAsSame()
    {
        using var reader = new PublishedFrameReader(_name, TimeProvider.System);
        _writer.Publish(_frame, DateTime.UtcNow.Ticks);
        var destination = new byte[Format.FrameSize];
        reader.ReadLatest(destination, Format, 1, out _);

        Assert.Equal(FrameRead.Same, reader.ReadLatest(destination, Format, 1, out _));
    }

    [Fact]
    public void NextFrameAtHalfRate_IsSkipped()
    {
        using var reader = new PublishedFrameReader(_name, TimeProvider.System);
        var destination = new byte[Format.FrameSize];
        _writer.Publish(_frame, DateTime.UtcNow.Ticks);
        reader.ReadLatest(destination, Format, PreviewRate.Half.Stride(), out _);
        _writer.Publish(_frame, DateTime.UtcNow.Ticks);

        FrameRead read = reader.ReadLatest(destination, Format, PreviewRate.Half.Stride(), out _);

        Assert.Equal(FrameRead.Same, read);
    }

    [Fact]
    public void SecondFrameAtHalfRate_IsReadAsNew()
    {
        using var reader = new PublishedFrameReader(_name, TimeProvider.System);
        var destination = new byte[Format.FrameSize];
        _writer.Publish(_frame, DateTime.UtcNow.Ticks);
        reader.ReadLatest(destination, Format, PreviewRate.Half.Stride(), out _);
        _writer.Publish(_frame, DateTime.UtcNow.Ticks);
        reader.ReadLatest(destination, Format, PreviewRate.Half.Stride(), out _);
        _writer.Publish(_frame, DateTime.UtcNow.Ticks);

        FrameRead read = reader.ReadLatest(destination, Format, PreviewRate.Half.Stride(), out ulong index);

        Assert.Equal(FrameRead.New, read);
        Assert.Equal(3UL, index);
    }

    [Fact]
    public void RestartedPublisherAtHalfRate_IsReadAsNew()
    {
        using var reader = new PublishedFrameReader(_name, TimeProvider.System);
        var destination = new byte[Format.FrameSize];
        _writer.Publish(_frame, DateTime.UtcNow.Ticks);
        _writer.Publish(_frame, DateTime.UtcNow.Ticks);
        reader.ReadLatest(destination, Format, PreviewRate.Half.Stride(), out _);
        _writer.InitializeHeader(Format);
        _writer.Publish(_frame, DateTime.UtcNow.Ticks);

        FrameRead read = reader.ReadLatest(destination, Format, PreviewRate.Half.Stride(), out ulong index);

        Assert.Equal(FrameRead.New, read);
        Assert.Equal(1UL, index);
    }

    [Fact]
    public void OldFrame_IsReadAsIdle()
    {
        using var reader = new PublishedFrameReader(_name, TimeProvider.System);
        _writer.Publish(_frame, DateTime.UtcNow.AddSeconds(-5).Ticks);

        Assert.Equal(FrameRead.Idle, reader.ReadLatest(new byte[Format.FrameSize], Format, 1, out _));
    }

    [Fact]
    public void MissingSection_IsReadAsIdle()
    {
        using var reader = new PublishedFrameReader($@"Local\WCamFrames.Missing.{Guid.NewGuid()}", TimeProvider.System);

        Assert.False(reader.TryReadFormat(out _));
        Assert.Equal(FrameRead.Idle, reader.ReadLatest(new byte[Format.FrameSize], Format, 1, out _));
    }

    public void Dispose()
    {
        _view.SafeMemoryMappedViewHandle.ReleasePointer();
        _view.Dispose();
        _file.Dispose();
    }
}
