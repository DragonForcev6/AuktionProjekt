using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests.Unit;

public class AuctionRulesTests
{
    [Theory] // AV-13
    [InlineData(-10, false)] 
    [InlineData(0, false)]  
    [InlineData(10, true)]   
    public void IsEnded_AtDeadline_ReturnsExpectedResult(
        long offsetTicks, bool expected)
    {
        var endTime = new DateTimeOffset(
            2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

        var clock = new FakeTimeProvider(
            endTime.AddTicks(offsetTicks));

        var result = AuctionRules.IsEnded(endTime, clock);

        Assert.Equal(expected, result);
    }

    private class FakeTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}