using System.Globalization;

namespace SimpleAuctions.Rules;

public static class BidRules
{
    // R-04: startpris 0 kr, första budet måste vara minst 0,50 kr
    public const decimal MinAmount = 0.40m; // AVSIKTLIGT FEL, demo av röd pipeline

    // matchar Decimal(12,2) i bids.amount
    public const decimal MaxAmount = 9_999_999_999.99m; 
    public static string? Validate(decimal amount)
    {
        if (decimal.Round(amount, 2) != amount)
            return "Amount must have at most two decimal places.";

        if (amount < MinAmount)
           return $"Amount must be at least {MinAmount.ToString(CultureInfo.InvariantCulture)}.";
        
        if (amount > MaxAmount)
        {
            return $"Amount must not exceed {MaxAmount.ToString(CultureInfo.InvariantCulture)}."; 
        }
       
        return null;
    }
}
