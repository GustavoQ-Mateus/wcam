namespace Wcam.App.Tests;

public class RestartPolicyTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 23, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RestartsWithinTheLimit_AreAllowed()
    {
        var policy = new RestartPolicy(3, TimeSpan.FromMinutes(5));

        Assert.True(policy.TryRestart(Start));
        Assert.True(policy.TryRestart(Start.AddMinutes(1)));
        Assert.True(policy.TryRestart(Start.AddMinutes(2)));
    }

    [Fact]
    public void RestartPastTheLimit_IsRefused()
    {
        var policy = new RestartPolicy(3, TimeSpan.FromMinutes(5));
        policy.TryRestart(Start);
        policy.TryRestart(Start.AddMinutes(1));
        policy.TryRestart(Start.AddMinutes(2));

        Assert.False(policy.TryRestart(Start.AddMinutes(3)));
    }

    [Fact]
    public void RestartsOlderThanTheWindow_StopCounting()
    {
        var policy = new RestartPolicy(3, TimeSpan.FromMinutes(5));
        policy.TryRestart(Start);
        policy.TryRestart(Start.AddMinutes(1));
        policy.TryRestart(Start.AddMinutes(2));

        Assert.True(policy.TryRestart(Start.AddMinutes(5)));
    }
}

public class HotkeyTests
{
    [Fact]
    public void ModifiersAndLetter_AreParsed()
    {
        Assert.Equal(new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Alt, 'W'), Hotkey.Parse("Ctrl+Alt+W"));
    }

    [Fact]
    public void FunctionKey_IsParsed()
    {
        Assert.Equal(new Hotkey(HotkeyModifiers.Windows | HotkeyModifiers.Shift, 0x7B), Hotkey.Parse("win + shift + f12"));
    }

    [Fact]
    public void ParsedHotkey_IsWrittenForPeople()
    {
        Assert.Equal("Win + Alt + W", Hotkey.Parse("Win+Alt+W")!.Text());
        Assert.Equal("Ctrl + Shift + F9", Hotkey.Parse("shift+ctrl+f9")!.Text());
    }

    [Theory]
    [InlineData("W")]
    [InlineData("Ctrl+Meta+W")]
    [InlineData("Ctrl+F25")]
    [InlineData("Ctrl+?")]
    public void InvalidText_IsRejected(string text)
    {
        Assert.Null(Hotkey.Parse(text));
    }
}

public class LocalizationTests
{
    [Theory]
    [InlineData("pt-BR", "pt-BR")]
    [InlineData("pt-PT", "pt-BR")]
    [InlineData("en-US", "en")]
    [InlineData("de-DE", "en")]
    public void SystemLanguage_ResolvesToASupportedLanguage(string tag, string language)
    {
        Assert.Equal(language, Localization.ResolveLanguage(tag));
    }

    [Fact]
    public void ProjectLocales_HaveTheTrayTexts()
    {
        string locales = Path.Combine(RepositoryRoot(), "locales");

        Localization portuguese = Localization.Load(locales, Localization.Portuguese);

        Assert.Equal("WCam: Ao vivo", portuguese.Text("tray.tooltip", "state", "Ao vivo"));
    }

    [Fact]
    public void BothLocales_HaveTheSameKeysTheAppUses()
    {
        string locales = Path.Combine(RepositoryRoot(), "locales");
        Localization english = Localization.Load(locales, Localization.English);
        Localization portuguese = Localization.Load(locales, Localization.Portuguese);
        string[] keys = ["app.show_code", "app.open_window", "app.overlay_hint", "app.hotkey", "app.hotkey_press", "app.hotkey_taken", "app.floating_preview", "app.source_back_short", "app.source_front_short", "app.overlay_first_hint", "tray.show_overlay", "tray.start_with_windows", "tray.agent_no_network", "tray.agent_port_busy", "overlay.panel", "overlay.preview_close", "app.name", "app.preview_rate", "app.preview_rate_hint", "app.preview_rate_full", "app.preview_rate_half", "app.preview_rate_half_short"];

        Assert.All(keys, key => Assert.NotEmpty(english.Text(key) + portuguese.Text(key)));
    }

    [Fact]
    public void BothLocales_HaveTheMainWindowTexts()
    {
        string locales = Path.Combine(RepositoryRoot(), "locales");
        Localization english = Localization.Load(locales, Localization.English);
        Localization portuguese = Localization.Load(locales, Localization.Portuguese);
        string[] keys =
        [
            "app.settings", "app.window_minimize", "app.window_maximize", "app.window_restore", "app.window_close",
            "app.status_live", "app.status_live_back", "app.status_live_front", "app.status_video",
            "app.status_paused", "app.status_paused_text", "app.pause_picture", "app.resume_picture", "app.status_camera_off", "app.status_waiting", "app.status_waiting_text",
            "app.status_connecting", "app.status_starting", "app.status_starting_text", "app.source", "app.picture",
            "app.source_videos", "app.freeze", "app.preview_camera_off", "app.qr_title", "app.qr_text",
            "app.detail_format", "app.detail_format_value", "app.detail_rate_value", "app.detail_cpu",
            "app.quality", "app.quality_hint", "app.status_video_empty", "app.status_video_empty_front", "app.camera_off_in_videos", "app.connected_for", "app.duration_seconds", "app.duration_minutes", "app.duration_hours", "controls.camera_on", "state.camera_off", "state.confirming", "state.problem", "console.state_connecting",
            "console.confirm_title", "console.confirm", "console.reject", "console.confirm_hint",
            "console.confirmation_phone", "console.confirmation_waiting", "console.pairing_expires",
            "console.preview_label", "console.preview_waiting", "console.details", "console.phone_title",
            "console.detail_bitrate", "console.detail_percent", "console.detail_none", "console.device_unknown",
            "console.timeline_empty", "console.virtual_camera_driver_missing", "console.virtual_camera_device_in_use",
            "console.virtual_camera_error", "controls.disconnect", "controls.camera_off", "camera.back", "camera.front",
        ];

        Assert.All(keys, key => Assert.NotEmpty(english.Text(key) + portuguese.Text(key)));
    }

    private static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "locales")))
        {
            directory = directory.Parent;
        }
        return directory!.FullName;
    }
}

public class AppSettingsTests
{
    [Fact]
    public void SavedSettings_AreLoadedBack()
    {
        string path = Path.Combine(Path.GetTempPath(), $"wcam-settings-{Guid.NewGuid()}.json");
        var settings = new AppSettings
        {
            ConsoleWindow = new WindowBounds(10, 20, 900, 700),
            OverlayPlacement = new EdgePlacement("primary", ScreenEdge.Bottom, 0.25),
            FloatingPreviewVisible = true,
            Hotkey = "Ctrl+Shift+F9",
            PreviewRate = PreviewRate.Half,
            HideFromCapture = false,
            DimPausedPreview = false,
        };

        settings.Save(path);
        AppSettings loaded = AppSettings.Load(path);
        File.Delete(path);

        Assert.Equal(settings, loaded);
    }

    [Fact]
    public void MissingFile_GivesDefaults()
    {
        AppSettings loaded = AppSettings.Load(Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid()}.json"));

        Assert.Equal(new AppSettings(), loaded);
        Assert.True(loaded.OverlayVisible);
    }

    [Fact]
    public void NewSettings_HideOverlaysFromCapture()
    {
        Assert.True(new AppSettings().HideFromCapture);
    }

    [Fact]
    public void NewSettings_DimThePausedPreview()
    {
        Assert.True(new AppSettings().DimPausedPreview);
    }

    [Fact]
    public void SettingsSavedBeforeDimPausedPreview_DimThePausedPreview()
    {
        string path = Path.Combine(Path.GetTempPath(), $"wcam-settings-{Guid.NewGuid()}.json");
        File.WriteAllText(path, "{ \"Hotkey\": \"Win+Alt+W\" }");

        AppSettings loaded = AppSettings.Load(path);
        File.Delete(path);

        Assert.True(loaded.DimPausedPreview);
    }

    [Fact]
    public void SettingsSavedBeforeHideFromCapture_HideOverlaysFromCapture()
    {
        string path = Path.Combine(Path.GetTempPath(), $"wcam-settings-{Guid.NewGuid()}.json");
        File.WriteAllText(path, "{ \"Hotkey\": \"Win+Alt+W\" }");

        AppSettings loaded = AppSettings.Load(path);
        File.Delete(path);

        Assert.True(loaded.HideFromCapture);
    }

    [Fact]
    public void NewSettings_ShowEveryFrame()
    {
        Assert.Equal(PreviewRate.Full, new AppSettings().PreviewRate);
    }

    [Fact]
    public void Preview_ChecksTwicePerCameraFrame()
    {
        Assert.Equal(TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60), PreviewRates.CheckInterval(30));
    }

    [Fact]
    public void FasterCameraFormat_MakesThePreviewCheckMoreOften()
    {
        Assert.Equal(TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 120), PreviewRates.CheckInterval(60));
    }

    [Fact]
    public void PreviewWithoutFrames_ChecksAtTheIdleInterval()
    {
        Assert.Equal(PreviewRates.IdleInterval, PreviewRates.CheckInterval(0));
    }

    [Fact]
    public void PreviewRate_DrawsEveryFrameOrEveryOther()
    {
        Assert.Equal(1, PreviewRate.Full.Stride());
        Assert.Equal(2, PreviewRate.Half.Stride());
    }

    [Fact]
    public void CorruptFile_GivesDefaults()
    {
        string path = Path.Combine(Path.GetTempPath(), $"wcam-settings-{Guid.NewGuid()}.json");
        File.WriteAllText(path, "{ not json");

        AppSettings loaded = AppSettings.Load(path);
        File.Delete(path);

        Assert.Equal(new AppSettings(), loaded);
    }
}

public class SingleInstanceTests
{
    [Fact]
    public void SecondInstance_IsRefusedAndAsksTheFirstToShow()
    {
        string name = $@"Local\WCam.Tests.{Guid.NewGuid()}";
        using SingleInstance? first = SingleInstance.TryAcquire(name);

        SingleInstance? second = SingleInstance.TryAcquire(name);

        Assert.NotNull(first);
        Assert.Null(second);
        Assert.True(first.ShowRequested.WaitOne(0));
    }

    [Fact]
    public void ReleasedInstance_CanBeAcquiredAgain()
    {
        string name = $@"Local\WCam.Tests.{Guid.NewGuid()}";
        SingleInstance.TryAcquire(name)!.Dispose();

        using SingleInstance? again = SingleInstance.TryAcquire(name);

        Assert.NotNull(again);
    }
}

public class StartupRegistrationTests
{
    [Fact]
    public void Enabling_WritesTheQuotedExecutableWithTheStartupArgument()
    {
        string key = $@"Software\WCam.Tests\{Guid.NewGuid()}";
        var registration = new StartupRegistration(key, @"C:\Program Files\WCam\WCam.exe");

        registration.Set(true);
        bool enabled = registration.IsEnabled;
        string? value = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(key)?.GetValue(StartupRegistration.ValueName) as string;
        Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(key);

        Assert.True(enabled);
        Assert.Equal("\"C:\\Program Files\\WCam\\WCam.exe\" --startup", value);
    }

    [Fact]
    public void Disabling_RemovesTheValue()
    {
        string key = $@"Software\WCam.Tests\{Guid.NewGuid()}";
        var registration = new StartupRegistration(key, @"C:\WCam.exe");
        registration.Set(true);

        registration.Set(false);
        bool enabled = registration.IsEnabled;
        Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(key);

        Assert.False(enabled);
    }
}

public class AgentStatusTests
{
    [Fact]
    public void ContractStatus_IsParsed()
    {
        const string json = """
            {"pairing": null,
             "session": {"state": "live"},
             "controls": {"frozen": true, "cameraOff": false, "mirror": true, "facing": "user"},
             "virtualCamera": {"state": "active", "source": "held"},
             "videoSource": {"timeline": {"clips": [{"id": "c1"}]}, "active": false}}
            """;

        AgentStatus status = AgentStatus.Parse(json);

        Assert.Equal(new AgentStatus(true, "held", "live", new Controls(true, false, true, Facing.User), false, true), status);
    }

    [Fact]
    public void StatusForTheMainScreen_IsParsed()
    {
        const string json = """
            {"pairing": {"expiresAt": "2026-12-05T10:02:00Z"},
             "session": {"state": "awaiting_confirmation", "deviceName": "iPhone · Safari", "confirmationCode": "92Q-M2H",
                         "confirmations": {"pc": true, "phone": false},
                         "video": {"width": 1920, "height": 1080, "fps": 30.0, "bitrateKbps": 9800, "codec": "H264"}},
             "virtualCamera": {"state": "unavailable", "reason": "driver_missing"},
             "process": {"cpuPercent": 12.5}}
            """;

        AgentStatus status = AgentStatus.Parse(json);

        Assert.Equal(new DateTimeOffset(2026, 12, 5, 10, 2, 0, TimeSpan.Zero), status.PairingExpiresAt);
        Assert.Equal("iPhone · Safari", status.DeviceName);
        Assert.Equal("92Q-M2H", status.ConfirmationCode);
        Assert.True(status.PcConfirmed);
        Assert.True(status.Confirming);
        Assert.Equal(new VideoMetrics(1920, 1080, 30.0, 9800, "H264"), status.Video);
        Assert.Equal("driver_missing", status.CameraProblem);
        Assert.Equal(12.5, status.CpuPercent);
    }

    [Fact]
    public void StatusWithoutSession_HasNoSession()
    {
        AgentStatus status = AgentStatus.Parse("""{"session": null, "controls": {"facing": null}}""");

        Assert.False(status.HasSession);
        Assert.Equal(Facing.None, status.Controls.Facing);
    }
}
