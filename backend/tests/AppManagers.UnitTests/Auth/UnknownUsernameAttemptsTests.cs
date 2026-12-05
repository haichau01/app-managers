using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;

namespace AppManagers.UnitTests.Auth;

public sealed class UnknownUsernameAttemptsTests
{
    private readonly AdjustableClock _clock = new();

    [Fact]
    public void FifthFailureLocksForFifteenMinutesThenCountsAgain()
    {
        var attempts = new UnknownUsernameAttempts(_clock);
        for (var failure = 1; failure < User.MaxFailedLogins; failure++)
        {
            Assert.False(attempts.RecordFailure("nguoi-la"));
        }

        var isLockedOnFifth = attempts.RecordFailure("nguoi-la");
        _clock.Advance(User.TemporaryLockDuration);

        Assert.True(isLockedOnFifth);
        Assert.False(attempts.IsLocked("nguoi-la"));
        Assert.False(attempts.RecordFailure("nguoi-la"));
    }

    [Fact]
    public void EachUsernameIsCountedSeparately()
    {
        var attempts = new UnknownUsernameAttempts(_clock);
        for (var failure = 1; failure <= User.MaxFailedLogins; failure++)
        {
            attempts.RecordFailure("nguoi-la");
        }

        Assert.True(attempts.IsLocked("nguoi-la"));
        Assert.False(attempts.IsLocked("nguoi-khac"));
    }

    private sealed class AdjustableClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 5, 2, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan duration) => _now += duration;
    }
}
