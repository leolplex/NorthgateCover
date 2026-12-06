namespace Northgate.BuildingBlocks.Calendar;

/// <summary>Configuration section "BusinessCalendar".</summary>
public sealed class BusinessCalendarOptions
{
    /// <summary>IANA time zone id that defines the business day (FR-006, EC-008).</summary>
    public string TimeZone { get; set; } = "Europe/Madrid";
}
