namespace Northgate.BuildingBlocks.Money;

/// <summary>
/// Euro amounts: decimal in code, INTEGER cents in storage, always shown with 2 decimals
/// (CLAUDE.md, 001 research R-05).
/// </summary>
public static class Money
{
    /// <summary>
    /// The same value with a scale of at least 2 decimals: 200000 becomes 200000.00. Adding
    /// 0.00m sets the scale without changing the value.
    /// </summary>
    public static decimal WithCents(decimal amount) => amount + 0.00m;

    /// <summary>The amount in whole cents; an amount with more than 2 decimals is a bug.</summary>
    public static long ToCents(decimal amount)
    {
        var cents = amount * 100m;
        if (cents != decimal.Truncate(cents))
        {
            throw new InvalidOperationException($"{amount} has more than 2 decimals.");
        }
        return decimal.ToInt64(cents);
    }

    /// <summary>Cents back to an amount with exactly 2 decimals, so 42000 is 420.00 and not 420.</summary>
    public static decimal FromCents(long cents) => WithCents(cents / 100m);
}
