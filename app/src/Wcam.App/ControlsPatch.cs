namespace Wcam.App;

internal static class ControlsPatch
{
    public static string Body(string field, string jsonValue) => $"{{\"{field}\":{jsonValue}}}";

    public static string ToggleMirror(bool mirrored) => Body("mirror", mirrored ? "false" : "true");
}
