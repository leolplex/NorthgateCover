namespace Northgate.Quoting.Contracts;

/// <summary>A rule violation: stable code, request field (or null) and message.</summary>
public sealed record QuoteError(string Code, string? Field, string Message);

/// <summary>
/// Validation codes and messages, copied from especificacion/001-quote/contracts/error-codes.md
/// and, for reviews, 008-quote-review/contracts/error-codes.md (the single source of wording;
/// QUOTE_EXPIRED and the AGENT_NAME codes are 003's, reused, the AGENT_NAME ones with field reviewerName; QUOTE_NOT_FOUND too).
/// </summary>
public static class QuoteErrorCode
{
    public const string BusinessNameRequired = "BUSINESS_NAME_REQUIRED";
    public const string BusinessNameTooLong = "BUSINESS_NAME_TOO_LONG";
    public const string BusinessTypeRequired = "BUSINESS_TYPE_REQUIRED";
    public const string BusinessTypeUnknown = "BUSINESS_TYPE_UNKNOWN";
    public const string InsuredValueRequired = "INSURED_VALUE_REQUIRED";
    public const string InsuredValueOutOfRange = "INSURED_VALUE_OUT_OF_RANGE";
    public const string InsuredValueTooPrecise = "INSURED_VALUE_TOO_PRECISE";
    public const string StartDateRequired = "START_DATE_REQUIRED";
    public const string StartDateOutOfWindow = "START_DATE_OUT_OF_WINDOW";
    public const string ReviewDecisionInvalid = "REVIEW_DECISION_INVALID";
    public const string ReviewReasonRequired = "REVIEW_REASON_REQUIRED";
    public const string AgentNameRequired = "AGENT_NAME_REQUIRED";
    public const string AgentNameTooLong = "AGENT_NAME_TOO_LONG";
    public const string QuoteNotFound = "QUOTE_NOT_FOUND";
    public const string QuoteExpired = "QUOTE_EXPIRED";
    public const string QuoteReviewNotNeeded = "QUOTE_REVIEW_NOT_NEEDED";
    public const string QuoteAlreadyReviewed = "QUOTE_ALREADY_REVIEWED";

    /// <summary>007's code, reused unchanged by the quote search (011 contracts/error-codes.md).</summary>
    public const string SearchPageInvalid = "SEARCH_PAGE_INVALID";

    public static class Messages
    {
        public const string BusinessNameRequired = "Enter the business name.";
        public const string BusinessNameTooLong = "The business name must be {businessNameMaxLength} characters or fewer.";
        public const string BusinessTypeRequired = "Choose a business type.";
        public const string BusinessTypeUnknown = "Choose one of the listed business types.";
        public const string InsuredValueRequired = "Enter the insured value.";
        public const string InsuredValueOutOfRange = "The insured value must be between {insuredValueMin} and {insuredValueMax}.";
        public const string InsuredValueTooPrecise = "The insured value can have at most 2 decimals.";
        public const string StartDateRequired = "Enter a valid start date.";
        public const string StartDateOutOfWindow = "The start date must be between {startDateMin} and {startDateMax}.";
        public const string ReviewDecisionInvalid = "Choose approve or decline.";
        public const string ReviewReasonRequired = "Enter why the quote is declined, in 500 characters or fewer.";
        public const string AgentNameRequired = "Enter your name.";
        public const string AgentNameTooLong = "Your name must be {agentNameMaxLength} characters or fewer.";
        public const string QuoteNotFound = "No quote has this reference.";
        public const string QuoteExpired = "Quote {quoteReference} expired on {validUntil}. Create a new quote.";
        public const string QuoteReviewNotNeeded = "Quote {quoteReference} does not need review.";
        public const string QuoteAlreadyReviewed = "Quote {quoteReference} has already been reviewed.";
        public const string SearchPageInvalid = "The page must be 1 or more and the page size from 1 to 100.";
    }
}
