namespace Northgate.Policy.Contracts;

/// <summary>A rule violation: stable code, request field (or null) and message.</summary>
public sealed record PolicyError(string Code, string? Field, string Message);

/// <summary>
/// Issue codes and messages, copied from
/// especificacion/003-issue-policy/contracts/error-codes.md (the single source of wording).
/// </summary>
public static class PolicyErrorCode
{
    public const string QuoteReferenceRequired = "QUOTE_REFERENCE_REQUIRED";
    public const string AgentNameRequired = "AGENT_NAME_REQUIRED";
    public const string AgentNameTooLong = "AGENT_NAME_TOO_LONG";
    public const string QuoteNotFound = "QUOTE_NOT_FOUND";
    public const string QuoteAlreadyIssued = "QUOTE_ALREADY_ISSUED";
    public const string QuoteExpired = "QUOTE_EXPIRED";
    public const string QuoteStartDatePassed = "QUOTE_START_DATE_PASSED";

    public static class Messages
    {
        public const string QuoteReferenceRequired = "Enter the quote reference.";
        public const string AgentNameRequired = "Enter your name.";
        public const string AgentNameTooLong = "Your name must be {agentNameMaxLength} characters or fewer.";
        public const string QuoteNotFound = "No quote has this reference.";
        public const string QuoteAlreadyIssued = "Quote {quoteReference} has already been issued as policy {policyNumber}.";
        public const string QuoteExpired = "Quote {quoteReference} expired on {validUntil}. Create a new quote.";
        public const string QuoteStartDatePassed = "The start date of quote {quoteReference}, {startDate}, has passed. Create a new quote.";
    }
}
