namespace Northgate.Policy.Contracts;

/// <summary>A rule violation: stable code, request field (or null) and message.</summary>
public sealed record PolicyError(string Code, string? Field, string Message);

/// <summary>
/// Issue and endorsement codes and messages, copied from
/// especificacion/003-issue-policy/contracts/error-codes.md and
/// especificacion/004-endorsement/contracts/error-codes.md and the later features' catalogues
/// (the single sources of wording).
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
    public const string QuoteReviewRequired = "QUOTE_REVIEW_REQUIRED";
    public const string QuoteReviewDeclined = "QUOTE_REVIEW_DECLINED";
    public const string EffectiveDateRequired = "EFFECTIVE_DATE_REQUIRED";
    public const string PolicyNotFound = "POLICY_NOT_FOUND";
    public const string PolicyNotActive = "POLICY_NOT_ACTIVE";
    public const string EndorsementDateOutOfTerm = "ENDORSEMENT_DATE_OUT_OF_TERM";
    public const string EndorsementDateBeforeCurrentVersion = "ENDORSEMENT_DATE_BEFORE_CURRENT_VERSION";
    public const string EndorsementNoChange = "ENDORSEMENT_NO_CHANGE";
    public const string PolicyChangedConcurrently = "POLICY_CHANGED_CONCURRENTLY";
    public const string SearchPageInvalid = "SEARCH_PAGE_INVALID";
    public const string SearchStatusInvalid = "SEARCH_STATUS_INVALID";
    public const string CancellationReasonRequired = "CANCELLATION_REASON_REQUIRED";

    public static class Messages
    {
        public const string QuoteReferenceRequired = "Enter the quote reference.";
        public const string AgentNameRequired = "Enter your name.";
        public const string AgentNameTooLong = "Your name must be {agentNameMaxLength} characters or fewer.";
        public const string QuoteNotFound = "No quote has this reference.";
        public const string QuoteAlreadyIssued = "Quote {quoteReference} has already been issued as policy {policyNumber}.";
        public const string QuoteExpired = "Quote {quoteReference} expired on {validUntil}. Create a new quote.";
        public const string QuoteStartDatePassed = "The start date of quote {quoteReference}, {startDate}, has passed. Create a new quote.";
        public const string QuoteReviewRequired = "Quote {quoteReference} needs review before a policy can be issued.";
        public const string QuoteReviewDeclined = "Quote {quoteReference} was declined in review and cannot be issued.";
        public const string EffectiveDateRequired = "Enter the effective date.";
        public const string PolicyNotFound = "No policy has this number.";
        public const string PolicyNotActive = "Policy {policyNumber} is not active and cannot be changed.";
        public const string EndorsementDateOutOfTerm = "The effective date must be between {earliest} and {termEndDate}.";
        public const string EndorsementDateBeforeCurrentVersion = "The effective date cannot be before {currentEffectiveDate}, when the current version starts.";
        public const string EndorsementNoChange = "The insured value is already {insuredValue}.";
        public const string PolicyChangedConcurrently = "The policy was changed by someone else. Reload and try again.";
        public const string SearchPageInvalid = "The page must be 1 or more and the page size from 1 to 100.";
        public const string SearchStatusInvalid = "The status must be ACTIVE, CANCELLED or EXPIRED.";
        public const string CancellationReasonRequired = "Enter why the policy is cancelled, in 500 characters or fewer.";
    }
}
