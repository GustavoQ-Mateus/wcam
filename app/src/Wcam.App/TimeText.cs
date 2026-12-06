using System.Globalization;
using System.Text.RegularExpressions;

namespace Wcam.App;

internal static partial class TimeText
{
    private const int SecondsPerMinute = 60;
    private const int SecondsPerHour = 3600;

    public static string ConnectedFor(TimeSpan elapsed, Localization texts, CultureInfo culture) =>
        texts.Text("app.connected_for", "duration", Duration(elapsed, texts, culture));

    public static string Duration(TimeSpan elapsed, Localization texts, CultureInfo culture)
    {
        int seconds = Math.Max(0, (int)elapsed.TotalSeconds);
        if (seconds >= SecondsPerHour)
        {
            return texts.Text(
                "app.duration_hours",
                ("hours", (seconds / SecondsPerHour).ToString(culture)),
                ("minutes", (seconds % SecondsPerHour / SecondsPerMinute).ToString("00", culture)));
        }
        if (seconds >= SecondsPerMinute)
        {
            return texts.Text(
                "app.duration_minutes",
                ("minutes", (seconds / SecondsPerMinute).ToString(culture)),
                ("seconds", (seconds % SecondsPerMinute).ToString("00", culture)));
        }
        return texts.Text("app.duration_seconds", "seconds", seconds.ToString(culture));
    }

    public static string Format(string key, Localization texts)
    {
        Match match = FormatKey().Match(key);
        if (!match.Success)
        {
            return key;
        }
        string resolution = $"format.resolution_{match.Groups[1].Value}";
        string frameRate = $"format.frame_rate_{match.Groups[2].Value}";
        if (!texts.Has(resolution) || !texts.Has(frameRate))
        {
            return key;
        }
        return texts.Text("format.name", ("resolution", texts.Text(resolution)), ("frameRate", texts.Text(frameRate)));
    }

    [GeneratedRegex("^([0-9]+p)([0-9]+)$")]
    private static partial Regex FormatKey();
}
