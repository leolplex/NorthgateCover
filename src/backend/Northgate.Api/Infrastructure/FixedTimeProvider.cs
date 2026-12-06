namespace Northgate.Api.Infrastructure;

/// <summary>
/// A clock pinned to one instant, used only in Development when BusinessCalendar:FixedNow is
/// set, so manual checks match quickstart.md (research R-07).
/// </summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
}
