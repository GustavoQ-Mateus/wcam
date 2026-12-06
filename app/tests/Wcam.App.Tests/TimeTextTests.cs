using System.Globalization;

namespace Wcam.App.Tests;

public class TimeTextTests
{
    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly Localization Texts = new(new Dictionary<string, string>
    {
        ["app.connected_for"] = "Conectado há {duration}",
        ["app.duration_seconds"] = "{seconds} s",
        ["app.duration_minutes"] = "{minutes} min {seconds} s",
        ["app.duration_hours"] = "{hours} h {minutes} min",
        ["format.name"] = "{resolution}, {frameRate}",
        ["format.resolution_1080p"] = "1080p",
        ["format.resolution_2160p"] = "4K",
        ["format.frame_rate_30"] = "30 fps",
    });

    [Fact]
    public void MinutesAndSeconds_ShowTwoDigitSeconds()
    {
        Assert.Equal("Conectado há 12 min 04 s", TimeText.ConnectedFor(TimeSpan.FromSeconds(724), Texts, Portuguese));
    }

    [Fact]
    public void UnderAMinute_ShowsOnlySeconds()
    {
        Assert.Equal("9 s", TimeText.Duration(TimeSpan.FromSeconds(9.8), Texts, Portuguese));
    }

    [Fact]
    public void OverAnHour_ShowsHoursAndTwoDigitMinutes()
    {
        Assert.Equal("2 h 05 min", TimeText.Duration(TimeSpan.FromMinutes(125.5), Texts, Portuguese));
    }

    [Fact]
    public void FormatKey_BecomesResolutionAndFrameRate()
    {
        Assert.Equal("4K, 30 fps", TimeText.Format("2160p30", Texts));
    }

    [Fact]
    public void UnknownFormatKey_IsShownAsIs()
    {
        Assert.Equal("1080p60", TimeText.Format("1080p60", Texts));
    }
}
