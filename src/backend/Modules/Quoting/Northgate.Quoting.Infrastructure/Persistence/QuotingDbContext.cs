using Microsoft.EntityFrameworkCore;
using Northgate.Quoting.Domain;

namespace Northgate.Quoting.Infrastructure.Persistence;

public sealed class QuotingDbContext(DbContextOptions<QuotingDbContext> options) : DbContext(options)
{
    public DbSet<Quote> Quotes => Set<Quote>();

    public DbSet<QuoteReview> QuoteReviews => Set<QuoteReview>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new QuoteConfiguration());
        modelBuilder.ApplyConfiguration(new QuoteReviewConfiguration());
    }
}
