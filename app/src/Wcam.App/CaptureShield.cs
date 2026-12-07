namespace Wcam.App;

internal sealed class CaptureShield(Action<nint, bool> apply)
{
    private readonly List<Func<nint>> _windows = [];

    public bool Hidden { get; private set; } = true;

    public void Add(Func<nint> handle) => _windows.Add(handle);

    public void Set(bool hidden)
    {
        Hidden = hidden;
        foreach (Func<nint> window in _windows)
        {
            Apply(window());
        }
    }

    public void Apply(nint handle)
    {
        if (handle == 0)
        {
            return;
        }
        apply(handle, Hidden);
    }
}
