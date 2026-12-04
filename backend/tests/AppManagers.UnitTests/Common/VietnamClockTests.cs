using System.Globalization;
using AppManagers.Shared.Common;

namespace AppManagers.UnitTests.Common;

public sealed class VietnamClockTests
{
    // 23:59:59 ngày 4/12 giờ Việt Nam là 16:59:59 UTC; 00:00 ngày 5/12 là 17:00 UTC
    [Theory]
    [InlineData("2026-12-04T16:59:59Z", "2026-12-04")]
    [InlineData("2026-12-04T17:00:00Z", "2026-12-05")]
    [InlineData("2026-12-04T00:30:00Z", "2026-12-04")]
    public void DateOfSplitsDaysAtVietnamMidnight(string instant, string expectedDate)
    {
        var date = VietnamClock.DateOf(DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture));

        Assert.Equal(DateOnly.Parse(expectedDate, CultureInfo.InvariantCulture), date);
    }

    [Fact]
    public void StartOfIsVietnamMidnightInUtc()
    {
        var start = VietnamClock.StartOf(new DateOnly(2026, 12, 5));

        Assert.Equal(new DateTimeOffset(2026, 12, 4, 17, 0, 0, TimeSpan.Zero), start);
        Assert.Equal(TimeSpan.Zero, start.Offset);
    }

    [Fact]
    public void TodayUsesTheGivenClock()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 12, 4, 17, 0, 0, TimeSpan.Zero));

        Assert.Equal(new DateOnly(2026, 12, 5), VietnamClock.Today(clock));
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
