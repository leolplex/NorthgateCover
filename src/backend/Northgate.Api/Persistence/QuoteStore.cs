using Northgate.Quoting.Application;
using Northgate.Quoting.Domain;

namespace Northgate.Api.Persistence;

/// <summary>Saves quotes with EF Core; the Quotes table rejects updates (trigger).</summary>
public sealed class QuoteStore(NorthgateDbContext db) : IQuoteStore
{
    public async Task AddAsync(Quote quote, CancellationToken cancellationToken)
    {
        db.Quotes.Add(quote);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
