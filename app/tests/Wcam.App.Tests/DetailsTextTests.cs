using System.Globalization;

namespace Wcam.App.Tests;

public class DetailsTextTests
{
    private static readonly Localization Texts = new(new Dictionary<string, string>
    {
        ["console.detail_none"] = "Sem dados",
        ["console.device_unknown"] = "Aparelho desconhecido",
        ["app.detail_format_value"] = "{width} × {height}, {fps} fps",
        ["app.detail_rate_value"] = "{mbps} Mbit/s, {codec}",
        ["console.detail_percent"] = "{percent}%",
    });

    private static readonly AgentStatus Live =
        new(true, "phone", "live", new Controls(false, false, false, Facing.Environment), false, false);

    [Fact]
    public void LiveSession_ShowsPhoneFormatRateAndProcessor()
    {
        AgentStatus status = Live with
        {
            DeviceName = "iPhone · Safari",
            Video = new VideoMetrics(1920, 1080, 29.97, 9400, "H264"),
            CpuPercent = 9.6,
        };

        IReadOnlyList<DetailLine> lines = DetailsText.Lines(status, Texts, CultureInfo.GetCultureInfo("pt-BR"));

        Assert.Equal(
            ["iPhone · Safari", "1920 × 1080, 30 fps", "9,4 Mbit/s, H.264", "10%"],
            lines.Select(line => line.Value));
    }

    [Fact]
    public void MissingMeasurements_ShowNoDataAndUnknownPhone()
    {
        IReadOnlyList<DetailLine> lines = DetailsText.Lines(Live, Texts, CultureInfo.GetCultureInfo("pt-BR"));

        Assert.Equal(["Aparelho desconhecido", "Sem dados", "Sem dados", "Sem dados"], lines.Select(line => line.Value));
    }

    [Fact]
    public void RateWithoutCodec_ShowsOnlyTheRate()
    {
        AgentStatus status = Live with { Video = new VideoMetrics(1280, 720, 30, 4200, null) };

        IReadOnlyList<DetailLine> lines = DetailsText.Lines(status, Texts, CultureInfo.InvariantCulture);

        Assert.Equal("4.2 Mbit/s", lines[2].Value);
    }
}
