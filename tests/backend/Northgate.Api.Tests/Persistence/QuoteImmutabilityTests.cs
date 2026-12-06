using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Northgate.Api.Tests.Infrastructure;
using Northgate.BuildingBlocks.Calendar;
using Northgate.BuildingBlocks.Rating;
using Northgate.Quoting.Domain;
using Northgate.Quoting.Infrastructure.Persistence;

namespace Northgate.Api.Tests.Persistence;

/// <summary>Saved quotes never change (FR-012, EC-014), enforced by the database itself.</summary>
public class QuoteImmutabilityTests(NorthgateApiFactory factory) : IClassFixture<NorthgateApiFactory>
{
    private int SaveCornerBooks()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuotingDbContext>();
        var calendar = scope.ServiceProvider.GetRequiredService<BusinessCalendar>();
        var quote = Quote.Create("Corner Books", BusinessType.RetailShop, 200_000.00m, new DateOnly(2026, 12, 5), calendar);
        db.Quotes.Add(quote);
        db.SaveChanges();
        return quote.Id;
    }

    [Fact]
    [Trait("Spec", "FR-012")]
    [Trait("Spec", "EC-014")]
    public void FR012_EC014_a_raw_update_is_rejected_and_the_quote_is_unchanged()
    {
        var id = SaveCornerBooks();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuotingDbContext>();

        var error = Assert.Throws<SqliteException>(() =>
            db.Database.ExecuteSql($"UPDATE Quotes SET AnnualPremium = 1 WHERE Id = {id}"));

        Assert.Contains("Quotes are immutable", error.Message, StringComparison.Ordinal);
        var stored = db.Quotes.AsNoTracking().Single(q => q.Id == id);
        Assert.Equal(420.00m, stored.AnnualPremium);
        Assert.Equal(new DateOnly(2027, 1, 4), stored.ValidUntil);
    }

    [Fact]
    [Trait("Spec", "FR-012")]
    [Trait("Spec", "EC-014")]
    public void FR012_EC014_an_update_through_ef_is_rejected()
    {
        var id = SaveCornerBooks();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuotingDbContext>();
        var quote = db.Quotes.Single(q => q.Id == id);

        db.Entry(quote).Property(q => q.BusinessName).CurrentValue = "Renamed";

        var error = Assert.Throws<DbUpdateException>(() => db.SaveChanges());
        Assert.Contains("Quotes are immutable", error.InnerException?.Message, StringComparison.Ordinal);
    }
}
