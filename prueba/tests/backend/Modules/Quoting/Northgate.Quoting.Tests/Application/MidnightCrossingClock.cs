namespace Northgate.Quoting.Tests.Application;

/// <summary>
/// A clock whose first reading is 23:59:59.999 on 2026-12-05 in Madrid; every later reading is
/// past business midnight. A use case that reads it more than once sees two business days.
/// </summary>
internal sealed class MidnightCrossingClock : TimeProvider
{
    private static readonly DateTimeOffset _beforeMidnight = new(2026, 12, 5, 23, 59, 59, 999, TimeSpan.FromHours(1));
    private int _readings;

    public override DateTimeOffset GetUtcNow() =>
        (_readings++ == 0 ? _beforeMidnight : _beforeMidnight.AddMilliseconds(2)).ToUniversalTime();
}
