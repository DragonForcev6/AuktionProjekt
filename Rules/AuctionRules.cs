using System.Globalization;

namespace SimpleAuctions.Rules;

public static class AuctionRules
{
    public static bool IsEnded(DateTimeOffset endTime, TimeProvider timeProvider)
    {
        return timeProvider.GetUtcNow() > endTime;
    }

    // R-04: startpriset får vara 0 (standard), aldrig minus,
    // högst två decimaler och högst samma maxbelopp som ett bud
     public static string? ValidateStartPrice(decimal startPrice)
    {
        if (decimal.Round(startPrice, 2) != startPrice)
            return "Start price must have at most two decimal places.";

        if (startPrice < 0)
            return "Start price must not be negative.";

        if (startPrice > BidRules.MaxAmount)
            return $"Start price must not exceed {BidRules.MaxAmount.ToString(CultureInfo.InvariantCulture)}.";

        return null;
    }
}