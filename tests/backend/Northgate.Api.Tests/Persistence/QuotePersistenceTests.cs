using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Northgate.BuildingBlocks.Calendar;
using Northgate.BuildingBlocks.Rating;
using Northgate.Quoting.Domain;
using Northgate.Quoting.Infrastructure.Persistence;

namespace Northgate.Api.Tests.Persistence;

public sealed class QuotePersistenceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly BusinessCalendar _calendar = new(
        new FakeTimeProvider(new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.FromHours(1))),
        new BusinessCalendarOptions());

    public QuotePersistenceTests()
    {
        _connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private QuotingDbContext NewContext() =>
        new(new DbContextOptionsBuilder<QuotingDbContext>().UseSqlite(_connection).Options);

    private int Save(Quote quote)
    {
        using var db = NewContext();
        db.Quotes.Add(quote);
        db.SaveChanges();
        return quote.Id;
    }

    private object? Scalar(string sql)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    [Fact]
    [Trait("Spec", "FR-002")]
    [Trait("Spec", "FR-009")]
    [Trait("Spec", "FR-010")]
    [Trait("Spec", "RC-06")]
    public void FR002_FR009_FR010_a_quote_round_trips_exactly()
    {
        // Created on 2028-01-15, so a 29 February start is inside the 60-day window (FR-006).
        var createdAt = new DateTimeOffset(2028, 1, 15, 10, 0, 0, TimeSpan.FromHours(1));
        var original = Quote.Create("Big Workshop", BusinessType.Workshop, 500_000.01m, new DateOnly(2028, 2, 29), _calendar, createdAt, Quote.DefaultReviewThreshold);
        var id = Save(original);

        using var db = NewContext();
        var loaded = db.Quotes.Single(q => q.Id == id);

        Assert.Equal("Big Workshop", loaded.BusinessName);
        Assert.Equal(BusinessType.Workshop, loaded.BusinessType);
        Assert.Equal(500_000.01m, loaded.InsuredValue);
        Assert.Equal(new PremiumBreakdown(2_250.00m, 225.00m, 0.00m, 2_475.00m), loaded.Breakdown);
        Assert.Equal(new DateOnly(2028, 2, 29), loaded.StartDate);
        Assert.Equal(new DateOnly(2029, 2, 27), loaded.TermEndDate);
        Assert.Equal(original.CreatedAt, loaded.CreatedAt);
        Assert.Equal(new DateOnly(2028, 1, 15), loaded.CreatedOn);
        Assert.Equal(new DateOnly(2028, 2, 14), loaded.ValidUntil);
        Assert.Equal(Quote.ReferenceFor(id), loaded.Reference);
    }

    [Fact]
    [Trait("Spec", "FR-003")]
    public void FR003_amounts_read_back_keep_two_decimals()
    {
        var id = Save(Quote.Create("Corner Books", BusinessType.RetailShop, 200_000.00m, new DateOnly(2026, 12, 5), _calendar));

        using var db = NewContext();
        var loaded = db.Quotes.Single(q => q.Id == id);

        Assert.Equal("420.00", loaded.AnnualPremium.ToString(CultureInfo.InvariantCulture));
        Assert.Equal("0.00", loaded.LargeValueLoading.ToString(CultureInfo.InvariantCulture));
        Assert.Equal("200000.00", loaded.InsuredValue.ToString(CultureInfo.InvariantCulture));
    }

    [Fact]
    [Trait("Spec", "FR-002")]
    [Trait("Spec", "RC-09")]
    public void FR002_amounts_are_stored_as_integer_cents_and_dates_as_iso_text()
    {
        var id = Save(Quote.Create("Bistro", BusinessType.Restaurant, 123_456.78m, new DateOnly(2027, 1, 15), _calendar));

        Assert.Equal("integer", Scalar($"SELECT typeof(AnnualPremium) FROM Quotes WHERE Id = {id}"));
        Assert.Equal(41975L, Scalar($"SELECT AnnualPremium FROM Quotes WHERE Id = {id}"));
        Assert.Equal(12345678L, Scalar($"SELECT InsuredValue FROM Quotes WHERE Id = {id}"));
        Assert.Equal("2027-01-15", Scalar($"SELECT StartDate FROM Quotes WHERE Id = {id}"));
        Assert.Equal("RESTAURANT", Scalar($"SELECT BusinessType FROM Quotes WHERE Id = {id}"));
    }
}
