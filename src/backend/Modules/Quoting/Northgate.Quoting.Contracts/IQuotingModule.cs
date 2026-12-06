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
}
