using System.Globalization;
using Northgate.BuildingBlocks.Calendar;
using Northgate.BuildingBlocks.Rating;

namespace Northgate.Quoting.Domain;

/// <summary>
/// A priced offer, immutable once created (FR-012, EC-014). A new price means a new quote.
/// </summary>
public sealed class Quote
{
    // For the persistence layer only; values are set through Create.
    private Quote()
    {
        BusinessName = string.Empty;
    }

    /// <summary>Database identity; 0 until the quote is saved.</summary>
    public int Id { get; private set; }

    /// <summary>Human-readable reference, Q-000001, once the quote is saved (FR-008).</summary>
    public string? Reference => Id == 0 ? null : ReferenceFor(Id);

    public string BusinessName { get; private set; }
    public BusinessType BusinessType { get; private set; }
    public decimal InsuredValue { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly TermEndDate { get; private set; }
    public decimal BasePremium { get; private set; }
    public decimal LargeValueLoading { get; private set; }
    public decimal MinimumAdjustment { get; private set; }
    public decimal AnnualPremium { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateOnly CreatedOn { get; private set; }
    public DateOnly ValidUntil { get; private set; }

    public PremiumBreakdown Breakdown => new(BasePremium, LargeValueLoading, MinimumAdjustment, AnnualPremium);

    public static string ReferenceFor(int id) => string.Create(CultureInfo.InvariantCulture, $"Q-{id:D6}");

    /// <summary>
    /// Prices and dates a quote from already validated values. The calendar supplies the
    /// instant, "today", the term end and the validity date.
    /// </summary>
    public static Quote Create(
        string businessName,
        BusinessType businessType,
        decimal insuredValue,
        DateOnly startDate,
        BusinessCalendar calendar)
    {
        ArgumentNullException.ThrowIfNull(calendar);
        return Create(businessName, businessType, insuredValue, startDate, calendar, calendar.Now);
    }

    /// <summary>
    /// As above, created at <paramref name="createdAt"/>: the instant the request was validated
    /// against, so the start-date window and the creation date share one business day (EC-008).
    /// </summary>
    public static Quote Create(
        string businessName,
        BusinessType businessType,
        decimal insuredValue,
        DateOnly startDate,
        BusinessCalendar calendar,
        DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(businessName);
        ArgumentNullException.ThrowIfNull(calendar);

        var breakdown = PremiumCalculator.Calculate(businessType, insuredValue);
        var createdOn = calendar.BusinessDateOf(createdAt);

        var quote = new Quote
        {
            BusinessName = businessName.Trim(),
            BusinessType = businessType,
            InsuredValue = insuredValue,
            StartDate = startDate,
            TermEndDate = BusinessCalendar.TermEnd(startDate),
            BasePremium = breakdown.BasePremium,
            LargeValueLoading = breakdown.LargeValueLoading,
            MinimumAdjustment = breakdown.MinimumAdjustment,
            AnnualPremium = breakdown.AnnualPremium,
            CreatedAt = createdAt,
            CreatedOn = createdOn,
            ValidUntil = BusinessCalendar.ValidUntil(createdOn),
        };
        quote.AssertInvariants();
        return quote;
    }

    private void AssertInvariants()
    {
        if (BasePremium + LargeValueLoading + MinimumAdjustment != AnnualPremium)
        {
            throw new InvalidOperationException("Breakdown lines must add up to the annual premium.");
        }
        if (AnnualPremium < PremiumCalculator.MinimumPremium)
        {
            throw new InvalidOperationException("The annual premium is below the minimum.");
        }
        if ((LargeValueLoading > 0) != (InsuredValue > PremiumCalculator.LargeValueThreshold))
        {
            throw new InvalidOperationException("Loading must apply exactly above the large-value threshold.");
        }
        if (!BusinessCalendar.StartDateWindowOn(CreatedOn).Contains(StartDate))
        {
            throw new InvalidOperationException("The start date must be in the window of the creation day.");
        }
    }
}
