using SimpleAuctions.Rules;
using System.Globalization;

namespace SimpleAuctions.Tests.Unit;

public class BidRulesTests
{
    // Gränsvärden kring Decimal(12,2): max 9 999 999 999,99
    [Theory]
    [InlineData("9999999999.99")] // pricis på gränsen giltigt
    [InlineData("0.01")] // minsta giltiga belopp
    public void Validate_AmountWithinLimits_ReturnsNull(string amount)
    {
        Assert.Null(BidRules.Validate(decimal.Parse(amount, CultureInfo.InvariantCulture)));
    }

    [Theory] // AV-02
    [InlineData("10000000000.00")]  // precis över gränsen
    [InlineData("99999999999999")]  // värdet från TC-16
    public void Validate_AmountAboveMax_ReturnsError(string amount)
    {
        Assert.NotNull(BidRules.Validate(decimal.Parse(amount, CultureInfo.InvariantCulture)));
    }
}
