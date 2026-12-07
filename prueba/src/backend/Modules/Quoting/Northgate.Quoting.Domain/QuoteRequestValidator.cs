using System.Globalization;
using Northgate.BuildingBlocks.Calendar;
using Northgate.BuildingBlocks.Money;
using Northgate.BuildingBlocks.Rating;
using Northgate.Quoting.Contracts;

namespace Northgate.Quoting.Domain;

/// <summary>Quote input as received: every field may be missing.</summary>
public sealed record QuoteRequest(string? BusinessName, string? BusinessType, decimal? InsuredValue, string? StartDate);

/// <summary>Quote input that passed every rule; the name is trimmed.</summary>
public sealed record ValidQuoteRequest(string BusinessName, BusinessType BusinessType, decimal InsuredValue, DateOnly StartDate);

public sealed record QuoteValidationResult(IReadOnlyList<QuoteError> Errors, ValidQuoteRequest? Value)
{
    public bool IsValid => Value is not null;
}

/// <summary>
/// Checks every quote field and reports all violations at once, at most one per field: the
/// first failing rule in error-codes.md order (FR-004..FR-007, FR-011).
/// </summary>
public sealed class QuoteRequestValidator(BusinessCalendar calendar)
{
    public static readonly int BusinessNameMaxLength = 200;
    public static readonly decimal InsuredValueMin = 10_000.00m;
    public static readonly decimal InsuredValueMax = 2_000_000.00m;
    public static readonly string DateFormat = "yyyy-MM-dd";

    public QuoteValidationResult Validate(QuoteRequest request) => Validate(request, calendar.Now);

    /// <summary>
    /// Validates against the business day of <paramref name="now"/>, so a caller that also
    /// creates the quote uses one reading of the clock for both (FR-006, EC-008).
    /// </summary>
    public QuoteValidationResult Validate(QuoteRequest request, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = new List<QuoteError>();

        var name = ValidateName(request.BusinessName, errors);
        var type = ValidateType(request.BusinessType, errors);
        var value = ValidateInsuredValue(request.InsuredValue, errors);
        var startDate = ValidateStartDate(request.StartDate, BusinessCalendar.StartDateWindowOn(calendar.BusinessDateOf(now)), errors);

        if (errors.Count > 0)
        {
            return new QuoteValidationResult(errors, null);
        }

        return new QuoteValidationResult(errors, new ValidQuoteRequest(name!, type!.Value, value!.Value, startDate!.Value));
    }

    private static string? ValidateName(string? raw, List<QuoteError> errors)
    {
        var name = raw?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            errors.Add(new(QuoteErrorCode.BusinessNameRequired, "businessName", QuoteErrorCode.Messages.BusinessNameRequired));
            return null;
        }
        if (name.Length > BusinessNameMaxLength)
        {
            var message = QuoteErrorCode.Messages.BusinessNameTooLong
                .Replace("{businessNameMaxLength}", BusinessNameMaxLength.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
            errors.Add(new(QuoteErrorCode.BusinessNameTooLong, "businessName", message));
            return null;
        }
        return name;
    }

    private static BusinessType? ValidateType(string? code, List<QuoteError> errors)
    {
        if (string.IsNullOrEmpty(code))
        {
            errors.Add(new(QuoteErrorCode.BusinessTypeRequired, "businessType", QuoteErrorCode.Messages.BusinessTypeRequired));
            return null;
        }
        if (!RateTable.TryFindByCode(code, out var entry))
        {
            errors.Add(new(QuoteErrorCode.BusinessTypeUnknown, "businessType", QuoteErrorCode.Messages.BusinessTypeUnknown));
            return null;
        }
        return entry.Type;
    }

    /// <summary>The insured-value rule alone, for an endorsement (004): the error, or null.</summary>
    public static QuoteError? CheckInsuredValue(decimal? value)
    {
        var errors = new List<QuoteError>(1);
        ValidateInsuredValue(value, errors);
        return errors.Count == 0 ? null : errors[0];
    }

    private static decimal? ValidateInsuredValue(decimal? value, List<QuoteError> errors)
    {
        if (value is null)
        {
            errors.Add(new(QuoteErrorCode.InsuredValueRequired, "insuredValue", QuoteErrorCode.Messages.InsuredValueRequired));
            return null;
        }
        if (value < InsuredValueMin || value > InsuredValueMax)
        {
            var message = QuoteErrorCode.Messages.InsuredValueOutOfRange
                .Replace("{insuredValueMin}", InsuredValueMin.ToString("N2", CultureInfo.InvariantCulture), StringComparison.Ordinal)
                .Replace("{insuredValueMax}", InsuredValueMax.ToString("N2", CultureInfo.InvariantCulture), StringComparison.Ordinal);
            errors.Add(new(QuoteErrorCode.InsuredValueOutOfRange, "insuredValue", message));
            return null;
        }
        if (decimal.Round(value.Value, 2) != value.Value)
        {
            errors.Add(new(QuoteErrorCode.InsuredValueTooPrecise, "insuredValue", QuoteErrorCode.Messages.InsuredValueTooPrecise));
            return null;
        }
        // Exactly 2 decimals from here on: 150000.000 and 150000 both become 150000.00, so the
        // quote, the database and the response carry one representation (FR-003, FR-005).
        return Money.WithCents(decimal.Round(value.Value, 2, MidpointRounding.ToEven));
    }

    private static DateOnly? ValidateStartDate(string? raw, DateWindow window, List<QuoteError> errors)
    {
        if (!DateOnly.TryParseExact(raw, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            errors.Add(new(QuoteErrorCode.StartDateRequired, "startDate", QuoteErrorCode.Messages.StartDateRequired));
            return null;
        }
        if (!window.Contains(date))
        {
            var message = QuoteErrorCode.Messages.StartDateOutOfWindow
                .Replace("{startDateMin}", window.Min.ToString(DateFormat, CultureInfo.InvariantCulture), StringComparison.Ordinal)
                .Replace("{startDateMax}", window.Max.ToString(DateFormat, CultureInfo.InvariantCulture), StringComparison.Ordinal);
            errors.Add(new(QuoteErrorCode.StartDateOutOfWindow, "startDate", message));
            return null;
        }
        return date;
    }
}
