using Microsoft.Win32.SafeHandles;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Threading;

namespace Wcam.App;

internal sealed unsafe class FramePump
{
    private readonly FrameSource _source;
    private readonly Action<FrameStep> _deliver;
    private readonly ManualResetEvent _stop = new(false);
    private readonly Thread _thread;
    private readonly Lock _gate = new();
    private bool _finished;
    private volatile PreviewRate _rate;

    public FramePump(FrameSource source, PreviewRate rate, Action<FrameStep> deliver)
    {
        _source = source;
        _rate = rate;
        _deliver = deliver;
        _thread = new Thread(Run) { IsBackground = true, Name = "WCam preview" };
    }

    public PreviewRate Rate
    {
        set => _rate = value;
    }

    public void Start() => _thread.Start();

    public void Stop()
    {
        lock (_gate)
        {
            if (!_finished)
            {
                _stop.Set();
            }
        }
    }

    private void Run()
    {
        SafeFileHandle timer = CreateTimer();
        try
        {
            bool showing = false;
            do
            {
                FrameStep step = _source.Read(_rate);
                if (step.Read == FrameRead.New || (step.Read == FrameRead.Idle && showing))
                {
                    showing = step.Read == FrameRead.New;
                    _deliver(step);
                }
                Arm(timer, step.Next);
            }
            while (Wait(timer));
        }
        finally
        {
            timer.Dispose();
            _source.Dispose();
            lock (_gate)
            {
                _finished = true;
                _stop.Dispose();
            }
        }
    }

    private bool Wait(SafeFileHandle timer)
    {
        Span<HANDLE> handles = [(HANDLE)timer.DangerousGetHandle(), (HANDLE)_stop.SafeWaitHandle.DangerousGetHandle()];
        return PInvoke.WaitForMultipleObjects(handles, false, PInvoke.INFINITE) == WAIT_EVENT.WAIT_OBJECT_0;
    }

    private static SafeFileHandle CreateTimer()
    {
        SafeFileHandle timer = PInvoke.CreateWaitableTimerEx(
            null,
            null,
            PInvoke.CREATE_WAITABLE_TIMER_HIGH_RESOLUTION,
            (uint)SYNCHRONIZATION_ACCESS_RIGHTS.TIMER_ALL_ACCESS);
        if (timer.IsInvalid)
        {
            timer.Dispose();
            timer = PInvoke.CreateWaitableTimerEx(null, null, 0, (uint)SYNCHRONIZATION_ACCESS_RIGHTS.TIMER_ALL_ACCESS);
        }
        return timer;
    }

    private static void Arm(SafeFileHandle timer, TimeSpan delay)
    {
        long due = -delay.Ticks;
        PInvoke.SetWaitableTimer(timer, in due, 0, null, null, false);
    }
}
