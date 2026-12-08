namespace SimpleAuctions.Services;

// AV-14: håller koll på misslyckade inloggningar.
// Efter MaxFailures misslyckade försök spärras nyckeln i BlockDuration.
// Nyckeln kan vara en e-postadress (spärr per konto) eller en IP-adress (spärr per IP).
// Allt sparas i serverns minne, precis som sessionerna.
public class LoginAttemptTracker(TimeProvider timeProvider)
{
    public const int MaxFailures = 5;
    public static readonly TimeSpan BlockDuration = TimeSpan.FromMinutes(5);

    private readonly Dictionary<string, Entry> _entries = new();
    private readonly Lock _lock = new(); // flera anrop kan komma samtidigt

    public void RegisterFailure(string key)
    {
        lock (_lock)
        {
            var now = timeProvider.GetUtcNow();
            var entry = _entries.GetValueOrDefault(key) ?? new Entry();

            // Redan spärrad: räkna inte fler försök, spärren gäller ändå.
            if (entry.BlockedUntil > now)
                return;

            entry.Failures++;

            if (entry.Failures >= MaxFailures)
            {
                entry.BlockedUntil = now + BlockDuration;
                entry.Failures = 0; // när spärren släpps börjar räkningen om
            }

            _entries[key] = entry;
        }
    }

    public bool IsBlocked(string key)
    {
        lock (_lock)
        {
            return _entries.TryGetValue(key, out var entry)
                && entry.BlockedUntil > timeProvider.GetUtcNow();
        }
    }

    public void Reset(string key)
    {
        lock (_lock)
        {
            _entries.Remove(key);
        }
    }

    private class Entry
    {
        public int Failures { get; set; }
        public DateTimeOffset? BlockedUntil { get; set; }
    }
}
