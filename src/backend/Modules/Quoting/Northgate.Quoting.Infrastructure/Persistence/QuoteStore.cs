using Microsoft.EntityFrameworkCore;
using Northgate.Quoting.Application;
using Northgate.Quoting.Domain;

namespace Northgate.Quoting.Infrastructure.Persistence;

/// <summary>Saves quotes with EF Core; the Quotes table rejects updates (trigger).</summary>
public sealed class QuoteStore(QuotingDbContext db) : IQuoteStore
{
    public async Task AddAsync(Quote quote, CancellationToken cancellationToken)
    {
        db.Quotes.Add(quote);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task<Quote?> FindAsync(int id, CancellationToken cancellationToken) =>
        db.Quotes.AsNoTracking().SingleOrDefaultAsync(quote => quote.Id == id, cancellationToken);
}
