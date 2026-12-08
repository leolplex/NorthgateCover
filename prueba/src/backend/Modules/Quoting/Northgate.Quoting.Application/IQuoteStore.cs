using Northgate.Quoting.Domain;

namespace Northgate.Quoting.Application;

/// <summary>Saves quotes and their reviews. Append-only: no update or delete (constitution Principle IV).</summary>
public interface IQuoteStore
{
    /// <summary>Saves a new quote; on return it has its id and reference.</summary>
    Task AddAsync(Quote quote, CancellationToken cancellationToken);

    /// <summary>The saved quote with this id and its review, or null. Read-only.</summary>
    Task<Quote?> FindAsync(int id, CancellationToken cancellationToken);

    /// <summary>
    /// Saves a quote's review. Throws <see cref="DuplicateReviewException"/> when the quote
    /// already has one, even one saved by a concurrent request (008:EC-001).
    /// </summary>
    Task AddReviewAsync(QuoteReview review, CancellationToken cancellationToken);

    /// <summary>
    /// One page of quotes with their reviews, newest first, and how many match in all: the quote
    /// with <paramref name="id"/> when given, else those whose business name contains
    /// <paramref name="businessName"/> ignoring case (wildcards matched as typed), else every
    /// quote. Read-only.
    /// </summary>
    Task<(IReadOnlyList<Quote> Items, int Total)> SearchAsync(
        int? id, string? businessName, int skip, int take, CancellationToken cancellationToken);
}

/// <summary>The quote already has a review; nothing was saved (008:EC-001).</summary>
public sealed class DuplicateReviewException : Exception
{
    public DuplicateReviewException() { }

    public DuplicateReviewException(string message) : base(message) { }

    public DuplicateReviewException(string message, Exception innerException) : base(message, innerException) { }
}
