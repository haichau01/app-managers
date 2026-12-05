using AppManagers.Shared.Common;

namespace AppManagers.UnitTests.Common;

public sealed class MoneyRoundingTests
{
    [Theory]
    [MemberData(nameof(MoneyExamples.Rounding), MemberType = typeof(MoneyExamples))]
    public void RoundsToWholeDongWithHalfGoingUp(RoundingExample example)
    {
        var rounded = MoneyRounding.ToWholeDong(example.Amount);

        Assert.Equal(example.Expected, rounded);
    }
}
