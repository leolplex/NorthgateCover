using System.Globalization;
using Northgate.Policy.Contracts;

namespace Northgate.Policy.Domain;

/// <summary>
/// The rules a quote and an agent must meet for a policy to be issued (003 FR-003, FR-010,
/// FR-018, EC-011, EC-012). "Not found" and "already issued" are the use case's checks.
/// </summary>
public static class IssueRules
{
    /// <summary>Longest agent name, after trimming (003 FR-010).</summary>
    public static readonly int AgentNameMaxLength = 100;

    private const string DateFormat = "yyyy-MM-dd";
    private const string QuoteReferenceField = "quoteReference";
    private const string AgentNameField = "agentName";

    /// <summary>The agent's name trimmed, or the error it breaks.</summary>
    public static (string? Name, PolicyError? Error) CheckAgentName(string? agentName)
    {
        var name = agentName?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return (null, new PolicyError(PolicyErrorCode.AgentNameRequired, AgentNameField, PolicyErrorCode.Messages.AgentNameRequired));
        }
        if (name.Length > AgentNameMaxLength)
        {
            var message = PolicyErrorCode.Messages.AgentNameTooLong
                .Replace("{agentNameMaxLength}", AgentNameMaxLength.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
            return (null, new PolicyError(PolicyErrorCode.AgentNameTooLong, AgentNameField, message));
        }
        return (name, null);
    }

    /// <summary>
    /// The first rule the quote breaks on <paramref name="today"/>, a business date: expiry
    /// (today after validUntil), then a start date already passed, then review: needed and not
    /// done, or declined (008:FR-004). Null when it can be issued.
    /// </summary>
    public static PolicyError? CheckQuote(IssuableQuote quote, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(quote);
        if (today > quote.ValidUntil)
        {
            var message = PolicyErrorCode.Messages.QuoteExpired
                .Replace("{quoteReference}", quote.Reference, StringComparison.Ordinal)
                .Replace("{validUntil}", Iso(quote.ValidUntil), StringComparison.Ordinal);
            return new PolicyError(PolicyErrorCode.QuoteExpired, QuoteReferenceField, message);
        }
        if (quote.StartDate < today)
        {
            var message = PolicyErrorCode.Messages.QuoteStartDatePassed
                .Replace("{quoteReference}", quote.Reference, StringComparison.Ordinal)
                .Replace("{startDate}", Iso(quote.StartDate), StringComparison.Ordinal);
            return new PolicyError(PolicyErrorCode.QuoteStartDatePassed, QuoteReferenceField, message);
        }
        return quote.Review switch
        {
            QuoteReviewState.Pending => new PolicyError(
                PolicyErrorCode.QuoteReviewRequired,
                QuoteReferenceField,
                PolicyErrorCode.Messages.QuoteReviewRequired.Replace("{quoteReference}", quote.Reference, StringComparison.Ordinal)),
            QuoteReviewState.Declined => new PolicyError(
                PolicyErrorCode.QuoteReviewDeclined,
                QuoteReferenceField,
                PolicyErrorCode.Messages.QuoteReviewDeclined.Replace("{quoteReference}", quote.Reference, StringComparison.Ordinal)),
            _ => null,
        };
    }

    /// <summary>The reference is missing, empty or only whitespace (003 FR-001).</summary>
    public static PolicyError QuoteReferenceRequired() =>
        new(PolicyErrorCode.QuoteReferenceRequired, QuoteReferenceField, PolicyErrorCode.Messages.QuoteReferenceRequired);

    /// <summary>No quote has the reference (003 FR-005, EC-006).</summary>
    public static PolicyError QuoteNotFound() =>
        new(PolicyErrorCode.QuoteNotFound, QuoteReferenceField, PolicyErrorCode.Messages.QuoteNotFound);

    /// <summary>A policy already exists for the quote (003 FR-004).</summary>
    public static PolicyError QuoteAlreadyIssued(string quoteReference, string policyNumber)
    {
        var message = PolicyErrorCode.Messages.QuoteAlreadyIssued
            .Replace("{quoteReference}", quoteReference, StringComparison.Ordinal)
            .Replace("{policyNumber}", policyNumber, StringComparison.Ordinal);
        return new PolicyError(PolicyErrorCode.QuoteAlreadyIssued, QuoteReferenceField, message);
    }

    private static string Iso(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);
}
