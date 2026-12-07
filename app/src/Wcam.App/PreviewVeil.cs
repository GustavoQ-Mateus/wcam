namespace Wcam.App;

internal static class PreviewVeil
{
    public static bool Visible(bool frozen, bool dimWhenPaused) => frozen && dimWhenPaused;
}
