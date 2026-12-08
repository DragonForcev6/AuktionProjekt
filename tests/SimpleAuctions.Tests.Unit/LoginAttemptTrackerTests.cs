using SimpleAuctions.Services;

namespace SimpleAuctions.Tests.Unit;

// AV-14: spärr i 5 minuter efter 5 misslyckade inloggningar
public class LoginAttemptTrackerTests
{
    private const string Email = "test@example.test";

    [Fact] // 4 försök är under gränsen
    public void IsBlocked_AfterFourFailures_ReturnsFalse()
    {
        // Förbered: ny klocka och ny tracker
        var clock = new FakeTimeProvider();
        var tracker = new LoginAttemptTracker(clock);

        // Gör: 4 misslyckade inloggningar
        for (int i = 0; i < 4; i++)
        {
            tracker.RegisterFailure(Email);
        }

        // Kontrollera: kontot ska inte vara spärrat
        Assert.False(tracker.IsBlocked(Email));
    }

    [Fact] // 5 försök är gränsen
    public void IsBlocked_AfterFiveFailures_ReturnsTrue()
    {
        var clock = new FakeTimeProvider();
        var tracker = new LoginAttemptTracker(clock);

        for (int i = 0; i < 5; i++)
        {
            tracker.RegisterFailure(Email);
        }

        Assert.True(tracker.IsBlocked(Email));
    }

    [Fact] // precis före 5 minuter: fortfarande spärrat
    public void IsBlocked_JustBeforeFiveMinutes_ReturnsTrue()
    {
        var clock = new FakeTimeProvider();
        var tracker = new LoginAttemptTracker(clock);

        for (int i = 0; i < 5; i++)
        {
            tracker.RegisterFailure(Email);
        }

        clock.Now = clock.Now.AddMinutes(4).AddSeconds(59);

        Assert.True(tracker.IsBlocked(Email));
    }

    [Fact] // efter 5 minuter: spärren släpps
    public void IsBlocked_AfterFiveMinutes_ReturnsFalse()
    {
        var clock = new FakeTimeProvider();
        var tracker = new LoginAttemptTracker(clock);

        for (int i = 0; i < 5; i++)
        {
            tracker.RegisterFailure(Email);
        }

        clock.Now = clock.Now.AddMinutes(5);

        Assert.False(tracker.IsBlocked(Email));
    }

    [Fact] // en lyckad inloggning nollställer räknaren
    public void Reset_AfterSuccessfulLogin_StartsCountingOver()
    {
        var clock = new FakeTimeProvider();
        var tracker = new LoginAttemptTracker(clock);

        for (int i = 0; i < 4; i++)
        {
            tracker.RegisterFailure(Email);
        }

        tracker.Reset(Email);
        tracker.RegisterFailure(Email);

        Assert.False(tracker.IsBlocked(Email));
    }

    [Fact] // ett spärrat konto påverkar inte andra konton
    public void IsBlocked_OtherAccount_ReturnsFalse()
    {
        var clock = new FakeTimeProvider();
        var tracker = new LoginAttemptTracker(clock);

        for (int i = 0; i < 5; i++)
        {
            tracker.RegisterFailure("a@example.test");
        }

        Assert.False(tracker.IsBlocked("b@example.test"));
    }

    private class FakeTimeProvider : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
