using System.IO.MemoryMappedFiles;
using Wcam.VirtualCamera;

namespace Wcam.App.Tests;

public unsafe class FrameSourceTests : IDisposable
{
    private static readonly FrameFormat SixtyFrames = new(1280, 720, 60);

    private readonly string _name = $@"Local\WCamFrames.SourceTests.{Guid.NewGuid()}";
    private readonly MemoryMappedFile _file;
    private readonly MemoryMappedViewAccessor _view;
    private readonly FrameChannel _writer;

    public FrameSourceTests()
    {
        _file = MemoryMappedFile.CreateNew(_name, FrameChannel.Capacity);
        _view = _file.CreateViewAccessor();
        byte* pointer = null;
        _view.SafeMemoryMappedViewHandle.AcquirePointer(ref pointer);
        _writer = new FrameChannel(pointer + _view.PointerOffset);
    }

    [Fact]
    public void NewFrame_IsDeliveredAndTheNextCheckFollowsTheCamera()
    {
        Publish(FrameFormat.Default);
        using var source = new FrameSource(OpenReader);

        FrameStep step = source.Read(PreviewRate.Full);
        step.Buffer?.Return();

        Assert.Equal(FrameRead.New, step.Read);
        Assert.NotNull(step.Buffer);
        Assert.Equal(PreviewRates.CheckInterval(30), step.Next);
    }

    [Fact]
    public void FasterCameraFormat_MakesTheNextCheckSooner()
    {
        Publish(SixtyFrames);
        using var source = new FrameSource(OpenReader);

        FrameStep step = source.Read(PreviewRate.Full);
        step.Buffer?.Return();

        Assert.Equal(PreviewRates.CheckInterval(60), step.Next);
    }

    [Fact]
    public void NextFrameAtHalfRate_IsNotDelivered()
    {
        Publish(FrameFormat.Default);
        using var source = new FrameSource(OpenReader);
        source.Read(PreviewRate.Half).Buffer?.Return();
        _writer.Publish(new byte[FrameFormat.Default.FrameSize], DateTime.UtcNow.Ticks);

        FrameStep step = source.Read(PreviewRate.Half);

        Assert.Equal(FrameRead.Same, step.Read);
        Assert.Null(step.Buffer);
    }

    [Fact]
    public void MissingFrames_WaitForTheIdleInterval()
    {
        using var source = new FrameSource(() => new PublishedFrameReader($@"Local\WCamFrames.Missing.{Guid.NewGuid()}", TimeProvider.System));

        FrameStep step = source.Read(PreviewRate.Full);

        Assert.Equal(FrameRead.Idle, step.Read);
        Assert.Equal(PreviewRates.IdleInterval, step.Next);
    }

    public void Dispose()
    {
        _view.SafeMemoryMappedViewHandle.ReleasePointer();
        _view.Dispose();
        _file.Dispose();
    }

    private PublishedFrameReader OpenReader() => new(_name, TimeProvider.System);

    private void Publish(FrameFormat format)
    {
        _writer.InitializeHeader(format);
        _writer.Publish(new byte[format.FrameSize], DateTime.UtcNow.Ticks);
    }
}
