namespace Northgate.Quoting.Contracts;

/// <summary>A rule violation: stable code, request field (or null) and message.</summary>
public sealed record QuoteError(string Code, string? Field, string Message);

/// <summary>
/// Validation codes and messages, copied from
/// especificacion/001-quote/contracts/error-codes.md (the single source of wording).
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
    }
}
