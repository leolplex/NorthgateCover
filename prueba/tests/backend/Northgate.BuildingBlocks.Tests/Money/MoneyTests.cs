using System.Globalization;
using MoneyRules = Northgate.BuildingBlocks.Money.Money;

namespace Northgate.BuildingBlocks.Tests.Money;

/// <summary>
/// Money is a building block of its own (002 FR-010, EC-006), so its rules are tested where it
/// lives, not only through the quote: amounts keep 2 decimals and convert exactly to and from
/// the INTEGER cents stored in the database.
/// </summary>
public sealed class MoneyTests
{
    [Theory]
    [Trait("Spec", "002:FR-010")]
    [Trait("Spec", "002:EC-006")]
    [InlineData("200000", "200000.00")]
    [InlineData("420.5", "420.50")]
    [InlineData("150.00", "150.00")]
    [InlineData("0", "0.00")]
    public void WithCents_keeps_the_value_and_shows_two_decimals(string amount, string expected)
    {
        var result = MoneyRules.WithCents(decimal.Parse(amount, CultureInfo.InvariantCulture));

        Assert.Equal(expected, result.ToString(CultureInfo.InvariantCulture));
    }

    [Theory]
    [Trait("Spec", "002:FR-010")]
    [InlineData("420.00", 42000)]
    [InlineData("0.01", 1)]
    [InlineData("2000000.00", 200000000)]
    [InlineData("0", 0)]
    public void ToCents_gives_whole_cents(string amount, long cents)
    {
        Assert.Equal(cents, MoneyRules.ToCents(decimal.Parse(amount, CultureInfo.InvariantCulture)));
    }

    [Fact]
    [Trait("Spec", "002:FR-010")]
    public void ToCents_rejects_an_amount_with_more_than_two_decimals()
    {
        var error = Assert.Throws<InvalidOperationException>(() => MoneyRules.ToCents(150.005m));

        // The amount in the message follows the current culture; the rule does not.
        Assert.EndsWith(" has more than 2 decimals.", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [Trait("Spec", "002:FR-010")]
    [InlineData(42000, "420.00")]
    [InlineData(1, "0.01")]
    [InlineData(0, "0.00")]
    public void FromCents_gives_the_amount_with_exactly_two_decimals(long cents, string expected)
    {
        Assert.Equal(expected, MoneyRules.FromCents(cents).ToString(CultureInfo.InvariantCulture));
    }
}
