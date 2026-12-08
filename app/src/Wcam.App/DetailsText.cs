using System.Globalization;

namespace Wcam.App;

internal sealed record DetailLine(string LabelKey, string Value);

internal static class DetailsText
{
    private const double KilobitsPerMegabit = 1000;
    private static readonly Dictionary<string, string> CodecNames = new() { ["H264"] = "H.264" };

    public static IReadOnlyList<DetailLine> Lines(AgentStatus status, Localization texts, CultureInfo culture)
    {
        string none = texts.Text("console.detail_none");
        VideoMetrics? video = status.Video;
        return
        [
            new("console.phone_title", status.DeviceName ?? texts.Text("console.device_unknown")),
            new("app.detail_format", video is null ? none : Format(video, texts, culture)),
            new("console.detail_bitrate", video?.BitrateKbps is int bitrate ? Rate(bitrate, video.Codec, texts, culture) : none),
            new("app.detail_cpu", status.CpuPercent is double cpu ? Percent(cpu, texts, culture) : none),
        ];
    }

    private static string Format(VideoMetrics video, Localization texts, CultureInfo culture) => texts.Text(
        "app.detail_format_value",
        ("width", video.Width.ToString(culture)),
        ("height", video.Height.ToString(culture)),
        ("fps", Math.Round(video.FramesPerSecond).ToString(culture)));

    private static string Rate(int bitrateKbps, string? codec, Localization texts, CultureInfo culture) => texts.Text(
        "app.detail_rate_value",
        ("mbps", (bitrateKbps / KilobitsPerMegabit).ToString("0.0", culture)),
        ("codec", codec is null ? string.Empty : CodecNames.GetValueOrDefault(codec, codec))).TrimEnd(' ', ',');

    private static string Percent(double cpu, Localization texts, CultureInfo culture) =>
        texts.Text("console.detail_percent", "percent", Math.Round(cpu).ToString(culture));
}
