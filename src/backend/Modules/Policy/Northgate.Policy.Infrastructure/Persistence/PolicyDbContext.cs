using Microsoft.EntityFrameworkCore;

namespace Northgate.Policy.Infrastructure.Persistence;

/// <summary>
/// The Policy module's tables: Policies, PolicyVersions, PremiumMovements (003 data-model.md).
/// Its migrations are recorded in __EFMigrationsHistory_Policy (research P-05).
/// </summary>
public sealed class PolicyDbContext(DbContextOptions<PolicyDbContext> options) : DbContext(options)
{
    public const string MigrationsHistoryTable = "__EFMigrationsHistory_Policy";

    public DbSet<Domain.Policy> Policies => Set<Domain.Policy>();

    // Part of the context, not of each caller's options: whoever builds it gets Policy's own
    // history table, and Quoting keeps the default one for R01 compatibility.
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);
        optionsBuilder.UseSqlite(sqlite => sqlite.MigrationsHistoryTable(MigrationsHistoryTable));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new PolicyConfiguration());
        modelBuilder.ApplyConfiguration(new PolicyVersionConfiguration());
        modelBuilder.ApplyConfiguration(new PremiumMovementConfiguration());
    }
}
