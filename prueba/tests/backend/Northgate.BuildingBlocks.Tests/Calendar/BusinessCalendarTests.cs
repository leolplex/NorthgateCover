using Microsoft.Extensions.Time.Testing;
using Northgate.BuildingBlocks.Calendar;

namespace Northgate.BuildingBlocks.Tests.Calendar;

public class BusinessCalendarTests
{
    private static BusinessCalendar CalendarAt(string instant) =>
        new(new FakeTimeProvider(DateTimeOffset.Parse(instant, System.Globalization.CultureInfo.InvariantCulture)),
            new BusinessCalendarOptions());

    private static DateOnly D(string iso) => DateOnly.ParseExact(iso, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    [Trait("Spec", "FR-006")]
    [Trait("Spec", "EC-007")]
    public void FR006_EC007_start_date_window_is_today_to_today_plus_60()
    {
        var calendar = CalendarAt("2026-12-05T10:00:00+01:00");

        var window = calendar.StartDateWindow;

        Assert.Equal(D("2026-12-05"), window.Min);
        Assert.Equal(D("2027-02-03"), window.Max);
        Assert.True(window.Contains(D("2026-12-05")));
        Assert.True(window.Contains(D("2027-02-03")));
        Assert.False(window.Contains(D("2026-12-04")));
        Assert.False(window.Contains(D("2027-02-04")));
    }

    [Fact]
    [Trait("Spec", "EC-008")]
    public void EC008_today_is_the_business_day_in_Madrid_late_evening()
    {
        Assert.Equal(D("2026-12-05"), CalendarAt("2026-12-05T23:59:00+01:00").Today);
    }

    [Fact]
    [Trait("Spec", "EC-008")]
    public void EC008_today_is_the_business_day_in_Madrid_when_UTC_is_still_the_previous_day()
    {
        // 00:30 in Madrid on 6 December is 23:30 UTC on 5 December.
        Assert.Equal(D("2026-12-06"), CalendarAt("2026-12-05T23:30:00Z").Today);
    }

    [Fact]
    [Trait("Spec", "EC-008")]
    public void EC008_time_zone_comes_from_configuration()
    {
        var calendar = new BusinessCalendar(
            new FakeTimeProvider(DateTimeOffset.Parse("2026-12-05T23:30:00Z", System.Globalization.CultureInfo.InvariantCulture)),
            new BusinessCalendarOptions { TimeZone = "America/New_York" });

        Assert.Equal(D("2026-12-05"), calendar.Today);
    }

    [Fact]
    [Trait("Spec", "FR-009")]
    [Trait("Spec", "EC-009")]
    [Trait("Spec", "US1-AS4")]
    public void FR009_EC009_valid_until_is_creation_date_plus_30_days()
    {
        Assert.Equal(D("2027-01-04"), BusinessCalendar.ValidUntil(D("2026-12-05")));
    }

    [Theory]
    [Trait("Spec", "FR-010")]
    [InlineData("2027-01-15", "2028-01-14")] // US1-AS5
    [InlineData("2028-02-29", "2029-02-27")] // EC-012
    [InlineData("2027-03-01", "2028-02-29")] // EC-013
    [InlineData("2026-12-05", "2027-12-04")] // US1-AS1
    public void FR010_term_ends_the_day_before_the_anniversary(string start, string end)
    {
        Assert.Equal(D(end), BusinessCalendar.TermEnd(D(start)));
    }

    [Fact]
    [Trait("Spec", "US1-AS5")]
    public void US1AS5_term_2027_01_15_ends_2028_01_14()
    {
        Assert.Equal(D("2028-01-14"), BusinessCalendar.TermEnd(D("2027-01-15")));
    }

    [Fact]
    [Trait("Spec", "EC-012")]
    public void EC012_leap_day_start_ends_27_February()
    {
        Assert.Equal(D("2029-02-27"), BusinessCalendar.TermEnd(D("2028-02-29")));
    }

    [Fact]
    [Trait("Spec", "EC-013")]
    public void EC013_term_crossing_a_leap_day_ends_the_day_before_the_anniversary()
    {
        Assert.Equal(D("2028-02-29"), BusinessCalendar.TermEnd(D("2027-03-01")));
    }

    [Fact]
    [Trait("Spec", "FR-009")]
    public void FR009_now_is_the_instant_from_the_time_provider()
    {
        Assert.Equal(
            DateTimeOffset.Parse("2026-12-05T09:00:00Z", System.Globalization.CultureInfo.InvariantCulture),
            CalendarAt("2026-12-05T10:00:00+01:00").Now);
    }
}
