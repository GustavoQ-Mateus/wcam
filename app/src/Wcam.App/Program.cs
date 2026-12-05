using Avalonia;
using Avalonia.Controls;

namespace Wcam.App;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        using SingleInstance? instance = SingleInstance.TryAcquire(SingleInstance.ProductName);
        if (instance is null)
        {
            return 0;
        }
        bool startup = args.Contains(StartupRegistration.StartupArgument);
        return AppBuilder.Configure(() => new App(instance, startup))
            .UsePlatformDetect()
            .StartWithClassicDesktopLifetime(args, lifetime => lifetime.ShutdownMode = ShutdownMode.OnExplicitShutdown);
    }
}
