namespace Wcam.App.Tests;

public sealed class ControlsPatchTests
{
    [Fact]
    public void MirrorWhenNotMirrored_AsksToMirror()
    {
        string body = ControlsPatch.ToggleMirror(mirrored: false);

        Assert.Equal("{\"mirror\":true}", body);
    }

    [Fact]
    public void MirrorWhenMirrored_AsksToStopMirroring()
    {
        string body = ControlsPatch.ToggleMirror(mirrored: true);

        Assert.Equal("{\"mirror\":false}", body);
    }

    [Fact]
    public void ControlChange_SendsOnlyThatField()
    {
        string body = ControlsPatch.Body("frozen", "true");

        Assert.Equal("{\"frozen\":true}", body);
    }
}
