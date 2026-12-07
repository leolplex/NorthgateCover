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

    /// <summary>
    /// The R01 insured-value rule (required, range, at most 2 decimals) on its own, for an
    /// endorsement (004 US2-AS4): the error, or null when the value is valid.
    /// </summary>
    QuoteError? CheckInsuredValue(decimal? insuredValue);

    /// <summary>
    /// Approves, or declines with a reason, a valid quote that needs review, once (008:FR-003):
    /// field errors first, then not found, expired or not needing review, then already reviewed
    /// (also when a concurrent review wins, EC-001). Returns the quote with its review.
    /// </summary>
    Task<ReviewQuoteResult> ReviewQuoteAsync(ReviewQuote request, CancellationToken cancellationToken);
}
