using SimpleAuctions.Rules;

using System.Globalization;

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

    [Theory] // R-04: startpriset får vara 0 (standard) och högst maxbeloppet
    [InlineData("0")]
    [InlineData("100.50")]
    [InlineData("9999999999.99")]
    public void ValidateStartPrice_ValidPrice_ReturnsNull(string price)
    {
        Assert.Null(AuctionRules.ValidateStartPrice(decimal.Parse(price, CultureInfo.InvariantCulture)));
    }

    [Theory] // R-04: aldrig minus, högst två decimaler, högst maxbeloppet
    [InlineData("-0.01", "Start price must not be negative.")]
    [InlineData("10.555", "Start price must have at most two decimal places.")]
    [InlineData("10000000000.00", "Start price must not exceed 9999999999.99.")]
    public void ValidateStartPrice_InvalidPrice_ReturnsError(string price, string expected)
    {
        Assert.Equal(expected, AuctionRules.ValidateStartPrice(decimal.Parse(price, CultureInfo.InvariantCulture)));
    }

    private class FakeTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}