namespace Northgate.BuildingBlocks.Calendar;

/// <summary>An inclusive range of business dates.</summary>
public sealed record DateWindow(DateOnly Min, DateOnly Max)
{
    public bool Contains(DateOnly date) => date >= Min && date <= Max;
}

/// <summary>
/// The only source of "now" and "today" for business rules: the injected clock, read in the
/// configured business time zone (research R-07, R-08).
/// </summary>
public sealed class BusinessCalendar
{
    public static readonly int StartDateWindowDays = 60;
    public static readonly int QuoteValidityDays = 30;

    private readonly TimeProvider _clock;
    private readonly TimeZoneInfo _zone;

    public BusinessCalendar(TimeProvider clock, BusinessCalendarOptions options)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(options);
        _clock = clock;
        _zone = TimeZoneInfo.FindSystemTimeZoneById(options.TimeZone);
    }

    /// <summary>The current instant.</summary>
    public DateTimeOffset Now => _clock.GetUtcNow();

    /// <summary>The current business day in the business time zone (EC-008).</summary>
    public DateOnly Today => BusinessDateOf(Now);

    /// <summary>Start dates accepted today: today to today + 60 days, inclusive (FR-006).</summary>
    public DateWindow StartDateWindow => StartDateWindowOn(Today);

    /// <summary>Start dates accepted on a given business day (FR-006).</summary>
    public static DateWindow StartDateWindowOn(DateOnly today) => new(today, today.AddDays(StartDateWindowDays));

    public DateOnly BusinessDateOf(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, _zone).DateTime);

    /// <summary>
    /// The day before the anniversary (FR-010). 29 February maps to 28 February, so the term
    /// ends 27 February (EC-012).
    /// </summary>
    public static DateOnly TermEnd(DateOnly startDate) => startDate.AddYears(1).AddDays(-1);

    /// <summary>Last day a quote is valid: creation date + 30 days, inclusive (FR-009, EC-009).</summary>
    public static DateOnly ValidUntil(DateOnly createdOn) => createdOn.AddDays(QuoteValidityDays);
}
