using Microsoft.EntityFrameworkCore;
using Northgate.Policy.Application;

namespace Northgate.Policy.Infrastructure.Persistence;

/// <summary>Saves policies with EF Core; the tables reject updates and deletes (triggers).</summary>
public sealed class PolicyStore(PolicyDbContext db) : IPolicyStore
{
    public async Task AddAsync(Domain.Policy policy, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(policy);
        db.Policies.Add(policy);

        // One SaveChanges is one transaction: policy, version and movement, or nothing.
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task<Domain.Policy?> FindByQuoteReferenceAsync(string quoteReference, CancellationToken cancellationToken) =>
        db.Policies
            .AsNoTracking()
            .AsSplitQuery()
            .Include(policy => policy.Versions)
            .Include(policy => policy.Movements)
            .SingleOrDefaultAsync(policy => policy.QuoteReference == quoteReference, cancellationToken);
}
