

namespace SimpleAuctions.Rules;

public static class AuctionRules
{
    public static bool IsEnded(DateTimeOffset endTime, TimeProvider timeProvider)
    {
        return timeProvider.GetUtcNow() > endTime;
    }

     public static string? ValidateStartPrice(decimal startPrice)
    {
        return null;
    }
}