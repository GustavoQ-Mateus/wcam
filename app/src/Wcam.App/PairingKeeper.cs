namespace Wcam.App;

internal sealed class PairingKeeper
{
    private static readonly TimeSpan Drift = TimeSpan.FromSeconds(2);
    private readonly ConsoleClient _client;
    private bool _opening;

    public PairingKeeper(ConsoleClient client)
    {
        _client = client;
    }

    public event Action? Changed;

    public Pairing? Current { get; private set; }

    public void Keep(DateTimeOffset? openExpiresAt, DateTimeOffset now)
    {
        if (_opening || !NeedsRenewal(openExpiresAt, now))
        {
            return;
        }
        _ = OpenAsync();
    }

    private bool NeedsRenewal(DateTimeOffset? openExpiresAt, DateTimeOffset now)
    {
        if (Current is null || Current.SecondsLeft(now) == 0)
        {
            return true;
        }
        return openExpiresAt is null || (openExpiresAt.Value - Current.ExpiresAt).Duration() > Drift;
    }

    private async Task OpenAsync()
    {
        _opening = true;
        try
        {
            if (await _client.OpenPairingAsync(CancellationToken.None) is { } pairing)
            {
                Current = pairing;
            }
        }
        finally
        {
            _opening = false;
            Changed?.Invoke();
        }
    }
}
