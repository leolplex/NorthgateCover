using Microsoft.Extensions.Time.Testing;
using Northgate.BuildingBlocks.Calendar;
using Northgate.BuildingBlocks.Rating;
using Northgate.Quoting.Contracts;
using Northgate.Quoting.Domain;

namespace Northgate.Quoting.Tests.Quotes;

public class QuoteRequestValidatorTests
{
    // Today is 2026-12-05 in Europe/Madrid.
    private static readonly QuoteRequestValidator _validator = new(new BusinessCalendar(
        new FakeTimeProvider(new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.FromHours(1))),
        new BusinessCalendarOptions()));

    private static QuoteRequest Valid() => new("Corner Books", "RETAIL_SHOP", 200_000.00m, "2026-12-05");

    private static QuoteError SingleError(QuoteRequest request)
    {
        var result = _validator.Validate(request);
        Assert.False(result.IsValid);
        return Assert.Single(result.Errors);
    }

    private static void AssertAccepted(QuoteRequest request)
    {
        var result = _validator.Validate(request);
        Assert.Empty(result.Errors);
        Assert.True(result.IsValid);
        Assert.NotNull(result.Value);
    }

    [Fact]
    [Trait("Spec", "FR-001")]
    public void FR001_a_valid_request_yields_typed_values()
    {
        var result = _validator.Validate(Valid() with { BusinessName = "  Corner Books  " });

        Assert.True(result.IsValid);
        Assert.Equal(
            new ValidQuoteRequest("Corner Books", BusinessType.RetailShop, 200_000.00m, new DateOnly(2026, 12, 5)),
            result.Value);
    }

    [Theory]
    [Trait("Spec", "FR-005")]
    [Trait("Spec", "FR-003")]
    [InlineData("150000")]
    [InlineData("150000.0")]
    [InlineData("150000.000")]
    public void FR005_FR003_an_accepted_insured_value_always_has_two_decimals(string input)
    {
        var value = decimal.Parse(input, System.Globalization.CultureInfo.InvariantCulture);

        var accepted = _validator.Validate(Valid() with { InsuredValue = value }).Value!.InsuredValue;

        Assert.Equal("150000.00", accepted.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    // Business name: FR-007, EC-010

    [Theory]
    [Trait("Spec", "FR-007")]
    [Trait("Spec", "EC-010")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void FR007_EC010_missing_empty_or_whitespace_name_is_required(string? name)
    {
        var error = SingleError(Valid() with { BusinessName = name });

        Assert.Equal(new QuoteError("BUSINESS_NAME_REQUIRED", "businessName", "Enter the business name."), error);
    }

    [Fact]
    [Trait("Spec", "FR-007")]
    [Trait("Spec", "EC-010")]
    public void FR007_EC010_name_of_201_characters_is_too_long()
    {
        var error = SingleError(Valid() with { BusinessName = new string('a', 201) });

        Assert.Equal(
            new QuoteError("BUSINESS_NAME_TOO_LONG", "businessName", "The business name must be 200 characters or fewer."),
            error);
    }

    [Fact]
    [Trait("Spec", "FR-007")]
    [Trait("Spec", "EC-010")]
    public void FR007_EC010_name_of_200_characters_after_trimming_is_accepted()
    {
        AssertAccepted(Valid() with { BusinessName = "  " + new string('a', 200) + "  " });
    }

    // Business type: FR-004, EC-011

    [Theory]
    [Trait("Spec", "FR-004")]
    [InlineData(null)]
    [InlineData("")]
    public void FR004_missing_type_is_required(string? type)
    {
        var error = SingleError(Valid() with { BusinessType = type });

        Assert.Equal(new QuoteError("BUSINESS_TYPE_REQUIRED", "businessType", "Choose a business type."), error);
    }

    [Theory]
    [Trait("Spec", "FR-004")]
    [Trait("Spec", "EC-011")]
    [InlineData("WAREHOUSE")]
    [InlineData("retail_shop")]
    [InlineData(" ")]
    public void FR004_EC011_unknown_type_is_rejected(string type)
    {
        var error = SingleError(Valid() with { BusinessType = type });

        Assert.Equal(
            new QuoteError("BUSINESS_TYPE_UNKNOWN", "businessType", "Choose one of the listed business types."),
            error);
    }

    // Insured value: FR-005, EC-001, EC-002, EC-003

    [Fact]
    [Trait("Spec", "FR-005")]
    public void FR005_missing_insured_value_is_required()
    {
        var error = SingleError(Valid() with { InsuredValue = null });

        Assert.Equal(new QuoteError("INSURED_VALUE_REQUIRED", "insuredValue", "Enter the insured value."), error);
    }

    [Theory]
    [Trait("Spec", "FR-005")]
    [Trait("Spec", "EC-001")]
    [Trait("Spec", "EC-002")]
    [InlineData("10000.00")]
    [InlineData("2000000.00")]
    public void FR005_EC001_EC002_limits_are_inclusive(string value)
    {
        AssertAccepted(Valid() with { InsuredValue = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture) });
    }

    [Theory]
    [Trait("Spec", "FR-005")]
    [Trait("Spec", "EC-001")]
    [Trait("Spec", "EC-002")]
    [Trait("Spec", "EC-003")]
    [InlineData("9999.99")]
    [InlineData("2000000.01")]
    [InlineData("0")]
    [InlineData("-5000")]
    public void FR005_EC001_EC002_EC003_value_outside_the_range_is_rejected(string value)
    {
        var error = SingleError(Valid() with { InsuredValue = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture) });

        Assert.Equal(
            new QuoteError(
                "INSURED_VALUE_OUT_OF_RANGE",
                "insuredValue",
                "The insured value must be between 10,000.00 and 2,000,000.00."),
            error);
    }

    [Fact]
    [Trait("Spec", "FR-005")]
    [Trait("Spec", "EC-003")]
    public void FR005_EC003_more_than_two_decimals_is_too_precise()
    {
        var error = SingleError(Valid() with { InsuredValue = 150_000.005m });

        Assert.Equal(
            new QuoteError("INSURED_VALUE_TOO_PRECISE", "insuredValue", "The insured value can have at most 2 decimals."),
            error);
    }

    [Fact]
    [Trait("Spec", "FR-005")]
    [Trait("Spec", "FR-011")]
    public void FR011_out_of_range_wins_over_too_precise()
    {
        Assert.Equal("INSURED_VALUE_OUT_OF_RANGE", SingleError(Valid() with { InsuredValue = 9_999.995m }).Code);
    }

    // Start date: FR-006, EC-007

    [Theory]
    [Trait("Spec", "FR-006")]
    [Trait("Spec", "EC-007")]
    [InlineData("2026-12-05")]
    [InlineData("2027-02-03")]
    public void FR006_EC007_today_and_today_plus_60_are_accepted(string date)
    {
        AssertAccepted(Valid() with { StartDate = date });
    }

    [Theory]
    [Trait("Spec", "FR-006")]
    [Trait("Spec", "EC-007")]
    [Trait("Spec", "US2-AS2")]
    [InlineData("2026-12-04")]
    [InlineData("2027-02-04")]
    public void FR006_EC007_yesterday_and_today_plus_61_are_out_of_window(string date)
    {
        var error = SingleError(Valid() with { StartDate = date });

        Assert.Equal(
            new QuoteError(
                "START_DATE_OUT_OF_WINDOW",
                "startDate",
                "The start date must be between 2026-12-05 and 2027-02-03."),
            error);
    }

    [Theory]
    [Trait("Spec", "FR-006")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2026-13-01")]
    [InlineData("05/12/2026")]
    public void FR006_missing_or_invalid_date_is_required(string? date)
    {
        var error = SingleError(Valid() with { StartDate = date });

        Assert.Equal(new QuoteError("START_DATE_REQUIRED", "startDate", "Enter a valid start date."), error);
    }

    // Combination: FR-011

    [Fact]
    [Trait("Spec", "FR-011")]
    [Trait("Spec", "US2-AS3")]
    public void FR011_every_invalid_field_is_reported_together_in_table_order()
    {
        var result = _validator.Validate(new QuoteRequest("", "WAREHOUSE", 3_000_000.00m, "2026-12-04"));

        Assert.False(result.IsValid);
        Assert.Null(result.Value);
        Assert.Equal(
            ["BUSINESS_NAME_REQUIRED", "BUSINESS_TYPE_UNKNOWN", "INSURED_VALUE_OUT_OF_RANGE", "START_DATE_OUT_OF_WINDOW"],
            result.Errors.Select(e => e.Code));
    }
}
