using Microsoft.EntityFrameworkCore;
using Northgate.Quoting.Domain;

namespace Northgate.Api.Persistence;

public sealed class NorthgateDbContext(DbContextOptions<NorthgateDbContext> options) : DbContext(options)
{
    public DbSet<Quote> Quotes => Set<Quote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new QuoteConfiguration());
    }
}
