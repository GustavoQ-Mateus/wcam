using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

namespace Wcam.App;

public sealed partial class App : Application
{
    private readonly SingleInstance _instance;
    private readonly bool _startup;
    private readonly CancellationTokenSource _stop = new();
    private Localization _texts = null!;
    private AppSettings _settings = new();
    private StartupRegistration _startupRegistration = null!;
    private ConsoleClient _client = null!;
    private JobAgentLauncher _launcher = null!;
    private AgentSupervisor _supervisor = null!;
    private TrayController _tray = null!;
    private MainWindow? _window;
    private AgentStatus _status = AgentStatus.Unknown;
    private Task _agent = Task.CompletedTask;
    private RegisteredWaitHandle? _showWait;
    private bool _quitting;

    public App()
        : this(null!, startup: false)
    {
    }

    internal App(SingleInstance instance, bool startup)
    {
        _instance = instance;
        _startup = startup;
    }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        _texts = Localization.Load(AppPaths.Locales, Localization.ResolveLanguage(CultureInfo.CurrentUICulture.Name));
        _settings = AppSettings.Load(AppPaths.Settings);
        _startupRegistration = new StartupRegistration(StartupRegistration.RunKey, AppPaths.Executable);
        _client = new ConsoleClient();
        _tray = new TrayController(this, _texts);
        _tray.Selected += OnTrayAction;
        _launcher = new JobAgentLauncher(AppPaths.Agent());
        _supervisor = new AgentSupervisor(_launcher, _client, SupervisorTiming.Product, TimeProvider.System);
        _supervisor.LifecycleChanged += _ => Dispatcher.UIThread.Post(Refresh);
        _agent = _supervisor.RunAsync(_stop.Token);
        _ = _client.WatchStatusAsync(status => Dispatcher.UIThread.Post(() => OnStatus(status)), _stop.Token);
        _showWait = ThreadPool.RegisterWaitForSingleObject(
            _instance.ShowRequested, (_, _) => Dispatcher.UIThread.Post(ShowWindow), null, Timeout.Infinite, false);
        Refresh();
        if (!_startup)
        {
            ShowWindow();
        }
        base.OnFrameworkInitializationCompleted();
    }

    private void OnStatus(AgentStatus status)
    {
        _status = status;
        Refresh();
    }

    private void Refresh()
    {
        AgentLifecycle lifecycle = _supervisor.Lifecycle;
        _tray.Show(lifecycle, _status, new TrayPreferences(_settings.OverlayVisible, _startupRegistration.IsEnabled));
        _window?.Show(lifecycle, _status);
    }

    private void ShowWindow()
    {
        if (_quitting)
        {
            return;
        }
        _window ??= CreateWindow();
        _window.Show();
        if (_window.WindowState == WindowState.Minimized)
        {
            _window.WindowState = WindowState.Normal;
        }
        _window.Activate();
    }

    private MainWindow CreateWindow()
    {
        var window = new MainWindow();
        window.Connect(_texts, _client, _startupRegistration);
        window.Show(_supervisor.Lifecycle, _status);
        WindowPlacement.Restore(window, _settings.ConsoleWindow);
        window.Closing += (_, _) => SaveSettings(_settings with { ConsoleWindow = WindowPlacement.Capture(window) });
        return window;
    }

    private void OnTrayAction(TrayAction action)
    {
        Controls controls = _status.Controls;
        switch (action)
        {
            case TrayAction.OpenConsole or TrayAction.ShowQr:
                ShowWindow();
                break;
            case TrayAction.ToggleFreeze:
                _ = _client.ChangeControlsAsync("frozen", ConsoleClient.Json(!controls.Frozen));
                break;
            case TrayAction.ToggleCamera:
                _ = _client.ChangeControlsAsync("cameraOff", ConsoleClient.Json(!controls.CameraOff));
                break;
            case TrayAction.ToggleMirror:
                _ = _client.ChangeControlsAsync("mirror", ConsoleClient.Json(!controls.Mirror));
                break;
            case TrayAction.SwitchCamera when controls.Facing != Facing.None:
                _ = _client.ChangeControlsAsync("facing", controls.Facing == Facing.User ? "\"environment\"" : "\"user\"");
                break;
            case TrayAction.ToggleVideo:
                _ = _client.SetVideoSourceAsync(!_status.VideoActive);
                break;
            case TrayAction.Disconnect:
                _ = _client.DisconnectAsync();
                break;
            case TrayAction.ToggleStartWithWindows:
                _startupRegistration.Set(!_startupRegistration.IsEnabled);
                break;
            case TrayAction.Quit:
                _ = QuitAsync();
                return;
        }
        Refresh();
    }

    private void SaveSettings(AppSettings settings)
    {
        _settings = settings;
        settings.Save(AppPaths.Settings);
    }

    private async Task QuitAsync()
    {
        if (_quitting)
        {
            return;
        }
        _quitting = true;
        _window?.Hide();
        _stop.Cancel();
        _showWait?.Unregister(null);
        await _agent;
        if (_window is not null)
        {
            _window.AllowClose = true;
            _window.Close();
        }
        _tray.Dispose();
        _launcher.Dispose();
        _client.Dispose();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }
}
