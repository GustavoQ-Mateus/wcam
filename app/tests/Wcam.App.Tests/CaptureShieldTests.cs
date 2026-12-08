namespace Wcam.App.Tests;

public sealed class CaptureShieldTests
{
    [Fact]
    public void TurningHidingOff_ReachesEveryOpenWindowAtOnce()
    {
        var applied = new List<(nint Handle, bool Hidden)>();
        var shield = new CaptureShield((handle, hidden) => applied.Add((handle, hidden)));
        shield.Add(() => 1);
        shield.Add(() => 2);
        shield.Add(() => 3);

        shield.Set(false);

        Assert.Equal([(1, false), (2, false), (3, false)], applied);
    }

    [Fact]
    public void TurningHidingBackOn_HidesEveryWindowAgain()
    {
        var applied = new List<(nint Handle, bool Hidden)>();
        var shield = new CaptureShield((handle, hidden) => applied.Add((handle, hidden)));
        shield.Add(() => 1);
        shield.Add(() => 2);
        shield.Add(() => 3);
        shield.Set(false);
        applied.Clear();

        shield.Set(true);

        Assert.Equal([(1, true), (2, true), (3, true)], applied);
    }

    [Fact]
    public void WindowNotOpenedYet_IsSkipped()
    {
        var applied = new List<(nint Handle, bool Hidden)>();
        var shield = new CaptureShield((handle, hidden) => applied.Add((handle, hidden)));
        shield.Add(() => 0);
        shield.Add(() => 7);

        shield.Set(false);

        Assert.Equal([(7, false)], applied);
    }

    [Fact]
    public void WindowOpenedLater_GetsTheCurrentChoice()
    {
        var applied = new List<(nint Handle, bool Hidden)>();
        var shield = new CaptureShield((handle, hidden) => applied.Add((handle, hidden)));
        shield.Set(false);

        shield.Apply(9);

        Assert.Equal([(9, false)], applied);
    }

    [Fact]
    public void NewShield_HidesFromCapture()
    {
        var applied = new List<(nint Handle, bool Hidden)>();
        var shield = new CaptureShield((handle, hidden) => applied.Add((handle, hidden)));

        shield.Apply(4);

        Assert.Equal([(4, true)], applied);
    }
}
