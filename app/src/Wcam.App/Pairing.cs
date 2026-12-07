using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Wcam.App;

internal sealed partial record Pairing(int Modules, string Path, DateTimeOffset ExpiresAt)
{
    public static Pairing? Parse(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        if (!root.TryGetProperty("qrSvg", out JsonElement svg) || !root.TryGetProperty("expiresAt", out JsonElement expires))
        {
            return null;
        }
        return FromSvg(svg.GetString() ?? string.Empty, expires.GetString() ?? string.Empty);
    }

    public static Pairing? FromSvg(string svg, string expiresAt)
    {
        Match size = ViewBox().Match(svg);
        Match path = DarkPath().Match(svg);
        if (!size.Success || !path.Success)
        {
            return null;
        }
        if (!DateTimeOffset.TryParse(expiresAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset expires))
        {
            return null;
        }
        return new Pairing(int.Parse(size.Groups[1].Value, CultureInfo.InvariantCulture), path.Groups[1].Value, expires);
    }

    public int SecondsLeft(DateTimeOffset now) => Math.Max(0, (int)Math.Ceiling((ExpiresAt - now).TotalSeconds));

    [GeneratedRegex("""viewBox="0 0 (\d+) \d+""")]
    private static partial Regex ViewBox();

    [GeneratedRegex("""<path[^>]*class="qrline"[^>]*\sd="([^"]+)""")]
    private static partial Regex DarkPath();
}
