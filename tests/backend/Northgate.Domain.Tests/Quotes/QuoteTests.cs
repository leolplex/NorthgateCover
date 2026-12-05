using System.Reflection;
using Microsoft.Extensions.Time.Testing;
using Northgate.Domain.Calendar;
using Northgate.Domain.Quotes;
using Northgate.Domain.Rating;

namespace Northgate.Domain.Tests.Quotes;

public class QuoteTests
{
    private static readonly BusinessCalendar _calendar = new(
        new FakeTimeProvider(new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.FromHours(1))),
        new BusinessCalendarOptions());

    private static Quote CornerBooks(string name = "Corner Books", string start = "2026-12-05") =>
        Quote.Create(name, BusinessType.RetailShop, 200_000.00m, DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture), _calendar);

    [Fact]
    [Trait("Spec", "FR-007")]
    public void FR007_the_business_name_is_trimmed()
    {
        Assert.Equal("Corner Books", CornerBooks("  Corner Books ").BusinessName);
    }

    [Fact]
    [Trait("Spec", "FR-002")]
    [Trait("Spec", "FR-003")]
    [Trait("Spec", "US1-AS1")]
    public void FR002_FR003_US1AS1_the_breakdown_comes_from_the_rating_rules()
    {
        var quote = CornerBooks();

        Assert.Equal(new PremiumBreakdown(420.00m, 0.00m, 0.00m, 420.00m), quote.Breakdown);
        Assert.Equal(420.00m, quote.AnnualPremium);
    }

    [Fact]
    [Trait("Spec", "FR-009")]
    [Trait("Spec", "US1-AS4")]
    public void FR009_US1AS4_creation_date_and_valid_until_come_from_the_calendar()
    {
        var quote = CornerBooks();

        Assert.Equal(new DateTimeOffset(2026, 12, 5, 9, 0, 0, TimeSpan.Zero), quote.CreatedAt);
        Assert.Equal(new DateOnly(2026, 12, 5), quote.CreatedOn);
        Assert.Equal(new DateOnly(2027, 1, 4), quote.ValidUntil);
    }

    [Fact]
    [Trait("Spec", "FR-010")]
    [Trait("Spec", "US1-AS5")]
    public void FR010_US1AS5_the_term_runs_to_the_day_before_the_anniversary()
    {
        var quote = CornerBooks(start: "2027-01-15");

        Assert.Equal(new DateOnly(2027, 1, 15), quote.StartDate);
        Assert.Equal(new DateOnly(2028, 1, 14), quote.TermEndDate);
    }

    [Fact]
    [Trait("Spec", "FR-012")]
    [Trait("Spec", "EC-014")]
    public void FR012_EC014_a_quote_exposes_no_public_setters()
    {
        var writable = typeof(Quote)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.SetMethod is { IsPublic: true })
            .Select(p => p.Name);

        Assert.Empty(writable);
    }

    [Fact]
    [Trait("Spec", "FR-008")]
    public void FR008_an_unsaved_quote_has_no_reference_yet()
    {
        Assert.Null(CornerBooks().Reference);
    }

    [Theory]
    [Trait("Spec", "FR-008")]
    [InlineData(1, "Q-000001")]
    [InlineData(42, "Q-000042")]
    [InlineData(1234567, "Q-1234567")]
    public void FR008_the_reference_is_derived_from_the_saved_id(int id, string reference)
    {
        Assert.Equal(reference, Quote.ReferenceFor(id));
    }
}
