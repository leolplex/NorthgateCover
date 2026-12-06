using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Northgate.Api.Persistence;

/// <summary>
/// Stores euro amounts as INTEGER cents (research R-05) and reads them back with exactly
/// 2 decimals, so 42000 is 420.00 and not 420.
/// </summary>
public sealed class MoneyCentsConverter() : ValueConverter<decimal, long>(
    amount => ToCents(amount),
    cents => FromCents(cents))
{
    public static long ToCents(decimal amount)
    {
        var cents = amount * 100m;
        if (cents != decimal.Truncate(cents))
        {
            throw new InvalidOperationException($"{amount} has more than 2 decimals.");
        }
        return decimal.ToInt64(cents);
    }

    // Adding 0.00m sets the decimal scale to 2 without changing the value.
    public static decimal FromCents(long cents) => (cents / 100m) + 0.00m;
}
