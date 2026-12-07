namespace Wcam.App;

internal enum PreviewRate
{
    Full,
    Half,
}

internal static class PreviewRates
{
    public static int Stride(this PreviewRate rate) => rate == PreviewRate.Half ? 2 : 1;
}
