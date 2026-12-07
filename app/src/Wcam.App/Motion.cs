using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Windows.Win32;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Wcam.App;

internal static unsafe class Motion
{
    public static readonly TimeSpan StateChange = TimeSpan.FromMilliseconds(220);
    public static readonly TimeSpan Background = TimeSpan.FromMilliseconds(180);
    public static readonly TimeSpan Press = TimeSpan.FromMilliseconds(140);
    public static readonly TimeSpan Dim = TimeSpan.FromMilliseconds(240);
    public static readonly Easing EaseOut = new SplineEasing(0.23, 1, 0.32, 1);
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(2);
    private static DateTimeOffset _checkedAt = DateTimeOffset.MinValue;
    private static bool _reduced;

    public static bool Reduced
    {
        get
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;
            if (now - _checkedAt < RefreshInterval)
            {
                return _reduced;
            }
            _checkedAt = now;
            int enabled = 1;
            _reduced = PInvoke.SystemParametersInfo(SYSTEM_PARAMETERS_INFO_ACTION.SPI_GETCLIENTAREAANIMATION, 0, &enabled, 0)
                && enabled == 0;
            return _reduced;
        }
    }

    public static double Ease(double progress) => EaseOut.Ease(Math.Clamp(progress, 0, 1));

    public static void Run(Visual visual, TimeSpan duration, Action<double> apply, Action? done = null)
    {
        TopLevel? top = TopLevel.GetTopLevel(visual);
        if (top is null || Reduced || duration <= TimeSpan.Zero)
        {
            apply(1);
            done?.Invoke();
            return;
        }
        DateTimeOffset start = DateTimeOffset.UtcNow;
        void Step(TimeSpan _)
        {
            double progress = (DateTimeOffset.UtcNow - start) / duration;
            apply(Ease(progress));
            if (progress < 1)
            {
                top.RequestAnimationFrame(Step);
                return;
            }
            done?.Invoke();
        }
        apply(0);
        top.RequestAnimationFrame(Step);
    }
}
