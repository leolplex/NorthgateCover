namespace Northgate.Policy.Tests.Application;

/// <summary>
/// Reads 23:59:59.999 on 2026-12-05 in Madrid until armed. Once armed, its first reading is
/// still that instant and every later one is past business midnight, so a use case that reads
/// it more than once sees two business days. (Adapted from the Quoting tests' helper.)
/// </summary>
internal sealed class MidnightCrossingClock : TimeProvider
{
    private static readonly DateTimeOffset _beforeMidnight = new(2026, 12, 5, 23, 59, 59, 999, TimeSpan.FromHours(1));
    private int _readingsSinceArmed = -1;

    public void Arm() => _readingsSinceArmed = 0;

    public override DateTimeOffset GetUtcNow() =>
        (_readingsSinceArmed < 0 || _readingsSinceArmed++ == 0
            ? _beforeMidnight
            : _beforeMidnight.AddMilliseconds(2)).ToUniversalTime();
}
