namespace Wcam.App.Tests;

public sealed class PreviewVeilTests
{
    [Fact]
    public void PausedWithDimOn_ShowsTheVeil()
    {
        Assert.True(PreviewVeil.Visible(frozen: true, dimWhenPaused: true));
    }

    [Fact]
    public void PausedWithDimOff_ShowsThePreviewWithoutTheVeil()
    {
        Assert.False(PreviewVeil.Visible(frozen: true, dimWhenPaused: false));
    }

    [Fact]
    public void LiveImage_NeverShowsTheVeil()
    {
        Assert.False(PreviewVeil.Visible(frozen: false, dimWhenPaused: true));
    }
}
