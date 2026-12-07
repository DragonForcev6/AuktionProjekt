namespace SimpleAuctions.Services;

// AV-14: håller koll på misslyckade inloggningar.
// Efter MaxFailures misslyckade försök spärras nyckeln i BlockDuration.
// Nyckeln kan vara en e-postadress (spärr per konto) eller en IP-adress (spärr per IP).
public class LoginAttemptTracker(TimeProvider timeProvider)
{
    public const int MaxFailures = 5;
    public static readonly TimeSpan BlockDuration = TimeSpan.FromMinutes(5);

    public void RegisterFailure(string key)
    {
        // Inte byggt än (TDD: testerna först)
    }

    public bool IsBlocked(string key)
    {
        return false; // Inte byggt än
    }

    public void Reset(string key)
    {
        // Inte byggt än
    }
}
