using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Northgate.Policy.Application;
using Northgate.Policy.Contracts;

namespace Northgate.Policy.Infrastructure.Persistence;

/// <summary>Saves policies with EF Core; the tables reject updates and deletes (triggers).</summary>
public sealed class PolicyStore(PolicyDbContext db) : IPolicyStore
{
    // SQLITE_CONSTRAINT_UNIQUE (extended result code 2067).
    private const int UniqueConstraintFailed = 2067;

    public async Task AddAsync(Domain.Policy policy, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(policy);
        db.Policies.Add(policy);
        try
        {
            // One SaveChanges is one transaction: policy, version and movement, or nothing.
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException error)
        {
            // Nothing was saved: forget the rows, so a later save in this scope does not retry them.
            db.ChangeTracker.Clear();
            if (error.InnerException is SqliteException { SqliteExtendedErrorCode: UniqueConstraintFailed } sqlite
                && sqlite.Message.Contains("Policies.QuoteReference", StringComparison.Ordinal))
            {
                throw new DuplicateQuoteException($"A policy already exists for quote {policy.QuoteReference}.", error);
            }
            throw;
        }
    }

    public Task<Domain.Policy?> FindAsync(int id, CancellationToken cancellationToken) =>
        db.Policies
            .AsNoTracking()
            .AsSplitQuery()
            .Include(policy => policy.Versions.OrderBy(version => version.Number))
            .Include(policy => policy.Movements.OrderBy(movement => movement.Id))
            .SingleOrDefaultAsync(policy => policy.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Domain.Policy> Items, int Total)> SearchAsync(
        int? id, string? businessName, PolicyStatus? status, DateOnly today, int skip, int take, CancellationToken cancellationToken)
    {
        var query = db.Policies.AsNoTracking();
        if (id is { } policyId)
        {
            query = query.Where(policy => policy.Id == policyId);
        }
        else if (!string.IsNullOrEmpty(businessName))
        {
            var pattern = "%" + businessName.Replace(@"\", @"\\", StringComparison.Ordinal)
                .Replace("%", @"\%", StringComparison.Ordinal)
                .Replace("_", @"\_", StringComparison.Ordinal) + "%";
            query = query.Where(policy => EF.Functions.Like(policy.BusinessName, pattern, @"\"));
        }
        query = status switch
        {
            PolicyStatus.Cancelled => query.Where(policy =>
                policy.Movements.Any(movement => movement.Type == PremiumMovementType.Cancellation)),
            PolicyStatus.Expired => query.Where(policy =>
                !policy.Movements.Any(movement => movement.Type == PremiumMovementType.Cancellation)
                && policy.TermEndDate < today),
            PolicyStatus.Active => query.Where(policy =>
                !policy.Movements.Any(movement => movement.Type == PremiumMovementType.Cancellation)
                && policy.TermEndDate >= today),
            _ => query,
        };
        var total = await query.CountAsync(cancellationToken).ConfigureAwait(false);
        var items = await query
            .OrderByDescending(policy => policy.Id)
            .Skip(skip)
            .Take(take)
            .AsSplitQuery()
            .Include(policy => policy.Versions.OrderBy(version => version.Number))
            .Include(policy => policy.Movements.OrderBy(movement => movement.Id))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        return (items, total);
    }

    public Task<Domain.Policy?> FindForChangeAsync(int id, CancellationToken cancellationToken) =>
        db.Policies
            .AsSplitQuery()
            .Include(policy => policy.Versions.OrderBy(version => version.Number))
            .Include(policy => policy.Movements.OrderBy(movement => movement.Id))
            .SingleOrDefaultAsync(policy => policy.Id == id, cancellationToken);

    public async Task SaveChangesAsync(Domain.Policy policy, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(policy);
        try
        {
            // Only inserts: a new version and movement, or a cancellation movement. One transaction.
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException error)
        {
            db.ChangeTracker.Clear();
            if (error.InnerException is SqliteException { SqliteExtendedErrorCode: UniqueConstraintFailed } sqlite
                && (sqlite.Message.Contains("PolicyVersions.", StringComparison.Ordinal)
                    || sqlite.Message.Contains("PremiumMovements.PolicyId", StringComparison.Ordinal)))
            {
                throw new ConcurrentChangeException($"Policy {policy.Number} was changed by another request.", error);
            }
            throw;
        }
    }

    public Task<Domain.Policy?> FindByQuoteReferenceAsync(string quoteReference, CancellationToken cancellationToken) =>
        db.Policies
            .AsNoTracking()
            .AsSplitQuery()
            .Include(policy => policy.Versions.OrderBy(version => version.Number))
            .Include(policy => policy.Movements.OrderBy(movement => movement.Id))
            .SingleOrDefaultAsync(policy => policy.QuoteReference == quoteReference, cancellationToken);

    public async Task<string?> FindPolicyNumberAsync(string quoteReference, CancellationToken cancellationToken)
    {
        // The unique index makes this at most one row.
        var ids = await db.Policies
            .Where(policy => policy.QuoteReference == quoteReference)
            .Select(policy => policy.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        return ids.Count == 0 ? null : Domain.Policy.NumberFor(ids[0]);
    }

    public async Task<IReadOnlyDictionary<string, string>> FindPolicyNumbersAsync(
        IReadOnlyCollection<string> quoteReferences, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(quoteReferences);
        if (quoteReferences.Count == 0)
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }
        // The unique index makes each reference at most one row.
        var rows = await db.Policies
            .Where(policy => quoteReferences.Contains(policy.QuoteReference))
            .Select(policy => new { policy.QuoteReference, policy.Id })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        return rows.ToDictionary(row => row.QuoteReference, row => Domain.Policy.NumberFor(row.Id), StringComparer.Ordinal);
    }
}
