using System.Globalization;
using Avalonia;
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
    private ConsoleClient _client = null!;
    private AgentSupervisor _supervisor = null!;
    private Task _agent = Task.CompletedTask;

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
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownRequested += (_, _) => Stop();
        }
        _texts = Localization.Load(AppPaths.Locales, Localization.ResolveLanguage(CultureInfo.CurrentUICulture.Name));
        _client = new ConsoleClient();
        _supervisor = new AgentSupervisor(
            new JobAgentLauncher(AppPaths.Agent()), _client, SupervisorTiming.Product, TimeProvider.System);
        _agent = _supervisor.RunAsync(_stop.Token);
        base.OnFrameworkInitializationCompleted();
    }

    private void Stop()
    {
        _stop.Cancel();
        _agent.Wait(SupervisorTiming.Product.StopTimeout + SupervisorTiming.Product.StopTimeout);
        _client.Dispose();
        Dispatcher.UIThread.InvokeShutdown();
    }
}
