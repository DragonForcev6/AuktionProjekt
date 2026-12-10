using SimpleAuctions.Rules;
using System.Globalization;

namespace SimpleAuctions.Tests.Unit;

public class BidRulesTests
{
    // Gränsvärden kring Decimal(12,2): max 9 999 999 999,99
    [Theory]
    [InlineData("9999999999.99")] // precis på gränsen giltigt
    [InlineData("0.50")] // minsta giltiga första bud (R-04)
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

    [Theory] // AV-09, R-04: första budet måste vara minst 0,50 kr
    [InlineData("0.49")] // precis under gränsen
    [InlineData("0")]
    [InlineData("-1")]
    public void Validate_AmountBelowMinimum_ReturnsError(string amount)
    {
        Assert.NotNull(BidRules.Validate(decimal.Parse(amount, CultureInfo.InvariantCulture)));
    }

    [Theory] // AV-05, R-06: varje bud måste vara minst 0,50 kr högre än högsta budet
    [InlineData("100.00")] // lika med högsta budet
    [InlineData("100.49")] // precis under gränsen
    public void Validate_AmountBelowCurrentPricePlusIncrement_ReturnsError(string amount)
    {
        Assert.NotNull(BidRules.Validate(decimal.Parse(amount, CultureInfo.InvariantCulture), currentPrice: 100m));
    }

    [Fact] // AV-05, R-06 precis på gränsen
    public void Validate_AmountAtCurrentPricePlusIncrement_ReturnsNull()
    {
        Assert.Null(BidRules.Validate(100.50m, currentPrice: 100m));
    }

    [Theory] // TC-15, R-02: högst två decimaler
    [InlineData("10.555")]  // samma belopp som Postman-anrop 14
    [InlineData("100.505")] // tre decimaler, men annars ett giltigt bud
    public void Validate_AmountWithThreeDecimals_ReturnsError(string amount)
    {
        Assert.Equal("Amount must have at most two decimal places.", BidRules.Validate(decimal.Parse(amount, CultureInfo.InvariantCulture)));
    }

    [Fact] // AV-10
    public void Validate_AmountAboveMax_MessageIsCultureInvariant()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("sv-SE");

            var error = BidRules.Validate(10_000_000_000.00m);

            Assert.NotNull (error);
            Assert.Contains("9999999999.99", error);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
