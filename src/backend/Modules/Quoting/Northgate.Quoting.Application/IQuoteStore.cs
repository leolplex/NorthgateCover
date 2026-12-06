using Northgate.Quoting.Domain;

namespace Northgate.Quoting.Application;

/// <summary>Saves quotes. Append-only: there is no update or delete (constitution Principle IV).</summary>
public interface IQuoteStore
{
    /// <summary>Saves a new quote; on return it has its id and reference.</summary>
    Task AddAsync(Quote quote, CancellationToken cancellationToken);
}
