using Microsoft.EntityFrameworkCore;
using Northgate.Quoting.Domain;

namespace Northgate.Quoting.Infrastructure.Persistence;

public sealed class QuotingDbContext(DbContextOptions<QuotingDbContext> options) : DbContext(options)
{
    public DbSet<Quote> Quotes => Set<Quote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new QuoteConfiguration());
    }
}
