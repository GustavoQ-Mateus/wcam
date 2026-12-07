namespace Wcam.App;

internal enum PreviewRate
{
    Full,
    Half,
}

internal static class PreviewRates
{
    public static readonly TimeSpan IdleInterval = TimeSpan.FromMilliseconds(250);
    private const int ChecksPerFrame = 2;

    public static int Stride(this PreviewRate rate) => rate == PreviewRate.Half ? 2 : 1;

    public static TimeSpan Interval(this PreviewRate rate, int framesPerSecond)
    {
        if (framesPerSecond <= 0)
        {
            return IdleInterval;
        }
        return TimeSpan.FromTicks(TimeSpan.TicksPerSecond * rate.Stride() / (framesPerSecond * ChecksPerFrame));
    }
}
