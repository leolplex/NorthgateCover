namespace Northgate.Quoting.Contracts;

/// <summary>
/// The only way code outside the Quoting module uses it (constitution Principle IX, 002 AR-1;
/// contracts/quoting-module.md). Each operation reads the business clock once.
/// </summary>
public interface IQuotingModule
{
    /// <summary>Values and limits the quote form needs, for today's business date.</summary>
    QuoteOptions GetQuoteOptions();

    /// <summary>Validates the request, then prices and saves the quote; or reports every error.</summary>
    Task<CreateQuoteResult> CreateQuoteAsync(CreateQuote request, CancellationToken cancellationToken);

    /// <summary>
    /// The saved quote with this reference, or null. The reference is trimmed and matched
    /// ignoring case; text that is not a quote reference (Q- and digits) finds nothing
    /// (003 EC-006). Read-only.
    /// </summary>
    Task<CreatedQuote?> FindQuoteAsync(string? reference, CancellationToken cancellationToken);
}
