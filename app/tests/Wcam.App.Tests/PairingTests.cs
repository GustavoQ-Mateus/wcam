namespace Wcam.App.Tests;

public class PairingTests
{
    private const string Svg = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 45 45" class="segno"><path fill="#fff" d="M0 0h45v45h-45z"/><path class="qrline" stroke="#000" d="M4 4.5h7m2 0h1"/></svg>
        """;

    [Fact]
    public void AgentQrSvg_GivesTheModulesAndTheDarkPath()
    {
        Pairing? pairing = Pairing.FromSvg(Svg, "2026-12-05T10:02:00Z");

        Assert.NotNull(pairing);
        Assert.Equal(45, pairing.Modules);
        Assert.Equal("M4 4.5h7m2 0h1", pairing.Path);
        Assert.Equal(new DateTimeOffset(2026, 12, 5, 10, 2, 0, TimeSpan.Zero), pairing.ExpiresAt);
    }

    [Fact]
    public void PairingResponse_IsParsed()
    {
        string json = $$"""{"url": "https://192.168.0.2:8443/cam#t=x", "qrSvg": {{System.Text.Json.JsonSerializer.Serialize(Svg)}}, "expiresAt": "2026-12-05T10:02:00Z"}""";

        Pairing? pairing = Pairing.Parse(json);

        Assert.NotNull(pairing);
        Assert.Equal(45, pairing.Modules);
    }

    [Fact]
    public void SvgWithoutTheDarkPath_IsRejected()
    {
        Assert.Null(Pairing.FromSvg("""<svg viewBox="0 0 45 45"></svg>""", "2026-12-05T10:02:00Z"));
    }

    [Fact]
    public void SecondsLeft_RoundUpAndStopAtZero()
    {
        var pairing = new Pairing(45, "M0 0", new DateTimeOffset(2026, 12, 5, 10, 2, 0, TimeSpan.Zero));

        Assert.Equal(2, pairing.SecondsLeft(new DateTimeOffset(2026, 12, 5, 10, 1, 58, 500, TimeSpan.Zero)));
        Assert.Equal(0, pairing.SecondsLeft(new DateTimeOffset(2026, 12, 5, 10, 3, 0, TimeSpan.Zero)));
    }
}
