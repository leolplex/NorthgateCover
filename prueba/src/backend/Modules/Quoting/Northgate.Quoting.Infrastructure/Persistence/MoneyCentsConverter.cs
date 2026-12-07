using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Northgate.BuildingBlocks.Money;

namespace Northgate.Quoting.Infrastructure.Persistence;

/// <summary>
/// Stores euro amounts as INTEGER cents (research R-05) and reads them back with exactly
/// 2 decimals, so 42000 is 420.00 and not 420.
/// </summary>
public sealed class MoneyCentsConverter() : ValueConverter<decimal, long>(
    amount => Money.ToCents(amount),
    cents => Money.FromCents(cents));
