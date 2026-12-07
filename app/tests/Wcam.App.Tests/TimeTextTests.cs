using System.Globalization;

namespace Wcam.App.Tests;

public class TimeTextTests
{
    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly Localization Texts = new(new Dictionary<string, string>
    {
        ["app.connected_for"] = "Conectado há {duration}",
        ["app.duration_seconds"] = "{seconds} s",
        ["app.duration_minutes"] = "{minutes} min",
        ["app.duration_hours"] = "{hours} h {minutes} min",
        ["format.name"] = "{resolution}, {frameRate}",
        ["format.resolution_1080p"] = "1080p",
        ["format.resolution_2160p"] = "4K",
        ["format.frame_rate_30"] = "30 fps",
    });

    [Fact]
    public void OverAMinute_ShowsOnlyMinutes()
    {
        Assert.Equal("Conectado há 12 min", TimeText.ConnectedFor(TimeSpan.FromSeconds(724), Texts, Portuguese));
    }

    [Fact]
    public void SecondsWithinTheSameMinute_KeepTheSameText()
    {
        string early = TimeText.ConnectedFor(TimeSpan.FromSeconds(720), Texts, Portuguese);

        string late = TimeText.ConnectedFor(TimeSpan.FromSeconds(779), Texts, Portuguese);

        Assert.Equal(early, late);
    }

    [Fact]
    public void ExactlyOneMinute_ShowsMinutes()
    {
        Assert.Equal("1 min", TimeText.Duration(TimeSpan.FromSeconds(60), Texts, Portuguese));
    }

    [Fact]
    public void UnderAMinute_ShowsOnlySeconds()
    {
        Assert.Equal("9 s", TimeText.Duration(TimeSpan.FromSeconds(9.8), Texts, Portuguese));
    }

    [Fact]
    public void OverAnHour_ShowsHoursAndMinutesWithoutLeadingZero()
    {
        Assert.Equal("2 h 5 min", TimeText.Duration(TimeSpan.FromMinutes(125.5), Texts, Portuguese));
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
