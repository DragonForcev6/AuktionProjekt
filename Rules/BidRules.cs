using System.Globalization;

namespace SimpleAuctions.Rules;

public static class BidRules
{
    // R-04: startpris 0 kr, första budet måste vara minst 0,50 kr
    public const decimal MinAmount = 0.50m;

public static class BidRules
{
    // R-04: startpris 0 kr, första budet måste vara minst 0,50 kr
    public const decimal MinAmount = 0.50m;

    // R-06: varje bud måste vara minst så här mycket högre än nuvarande pris
    public const decimal MinIncrement = 0.50m;

    // Matchar Decimal(12,2) i Bud.amount
    public const decimal MaxAmount = 9_999_999_999.99m;
}
    public static string? Validate(decimal amount, decimal? currentPrice = null)
    {
        if (decimal.Round(amount, 2) != amount)
            return "Amount must have at most two decimal places.";

        if (amount < MinAmount)
           return $"Amount must be at least {MinAmount.ToString(CultureInfo.InvariantCulture)}.";

        if (currentPrice is not null && amount < currentPrice.Value + MinIncrement)
           return $"Amount must be at least {(currentPrice.Value + MinIncrement).ToString(CultureInfo.InvariantCulture)}.";
        
        if (amount > MaxAmount)
        {
            return $"Amount must not exceed {MaxAmount.ToString(CultureInfo.InvariantCulture)}."; 
        }
       
        return null;
    }
}
