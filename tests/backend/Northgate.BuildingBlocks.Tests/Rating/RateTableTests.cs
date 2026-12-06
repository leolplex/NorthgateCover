using Northgate.BuildingBlocks.Rating;

namespace Northgate.BuildingBlocks.Tests.Rating;

public class RateTableTests
{
    [Theory]
    [Trait("Spec", "FR-004")]
    [InlineData(BusinessType.Office, "OFFICE", "Office", "1.20")]
    [InlineData(BusinessType.RetailShop, "RETAIL_SHOP", "Retail shop", "2.10")]
    [InlineData(BusinessType.Restaurant, "RESTAURANT", "Restaurant", "3.40")]
    [InlineData(BusinessType.Workshop, "WORKSHOP", "Workshop", "4.50")]
    public void FR004_each_business_type_has_its_code_name_and_rate(
        BusinessType type, string code, string name, string rate)
    {
        var entry = RateTable.For(type);

        Assert.Equal(type, entry.Type);
        Assert.Equal(code, entry.Code);
        Assert.Equal(name, entry.Name);
        Assert.Equal(decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture), entry.RatePerThousand);
    }

    [Fact]
    [Trait("Spec", "FR-004")]
    public void FR004_the_table_lists_exactly_the_four_types_in_order()
    {
        Assert.Equal(
            ["OFFICE", "RETAIL_SHOP", "RESTAURANT", "WORKSHOP"],
            RateTable.All.Select(e => e.Code));
    }

    [Theory]
    [Trait("Spec", "FR-004")]
    [Trait("Spec", "EC-011")]
    [InlineData("OFFICE", true)]
    [InlineData("RETAIL_SHOP", true)]
    [InlineData("WORKSHOP", true)]
    [InlineData("office", false)]
    [InlineData("Office", false)]
    [InlineData("WAREHOUSE", false)]
    [InlineData("", false)]
    public void FR004_EC011_only_the_four_exact_codes_are_recognised(string code, bool known)
    {
        Assert.Equal(known, RateTable.TryFindByCode(code, out _));
    }
}
