using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Northgate.Quoting.Application;
using Northgate.Quoting.Domain;

namespace Northgate.Quoting.Infrastructure.Persistence;

/// <summary>Saves quotes and reviews with EF Core; their tables reject updates (triggers).</summary>
public sealed class QuoteStore(QuotingDbContext db) : IQuoteStore
{
    // SQLITE_CONSTRAINT_UNIQUE: the unique index on QuoteReviews.QuoteId (008:EC-001).
    private const int UniqueConstraintFailed = 2067;

    public async Task AddAsync(Quote quote, CancellationToken cancellationToken)
    {
        db.Quotes.Add(quote);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task<Quote?> FindAsync(int id, CancellationToken cancellationToken) =>
        db.Quotes.AsNoTracking().Include(quote => quote.Review).SingleOrDefaultAsync(quote => quote.Id == id, cancellationToken);

    public async Task AddReviewAsync(QuoteReview review, CancellationToken cancellationToken)
    {
        db.QuoteReviews.Add(review);
        try
        {
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException error)
        {
            db.ChangeTracker.Clear();
            if (error.InnerException is SqliteException { SqliteExtendedErrorCode: UniqueConstraintFailed } sqlite
                && sqlite.Message.Contains("QuoteReviews.QuoteId", StringComparison.Ordinal))
            {
                throw new DuplicateReviewException($"Quote {Quote.ReferenceFor(review.QuoteId)} already has a review.", error);
            }
            throw;
        }
    }
}
