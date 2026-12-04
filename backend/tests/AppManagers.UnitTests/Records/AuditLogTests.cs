using AppManagers.Shared.Records;

namespace AppManagers.UnitTests.Records;

public sealed class AuditLogTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 1, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(ActorType.User, 7L)]
    [InlineData(ActorType.Admin, null)]
    [InlineData(ActorType.System, null)]
    public void AcceptsUserOnlyForUserActions(ActorType actorType, long? userId)
    {
        var auditLog = AuditLog.Create(actorType, userId, "RESET_PASSWORD", "users", 1, null, null, Now);

        Assert.Equal(actorType, auditLog.ActorType);
        Assert.Equal(userId, auditLog.UserId);
    }

    // T3: lệnh admin không được ghi như người dùng, người dùng không được ghi thiếu người làm
    [Theory]
    [InlineData(ActorType.User, null)]
    [InlineData(ActorType.Admin, 7L)]
    [InlineData(ActorType.System, 7L)]
    public void RejectsUserNotMatchingActorType(ActorType actorType, long? userId)
    {
        Assert.Throws<ArgumentException>(() =>
            AuditLog.Create(actorType, userId, "RESET_PASSWORD", "users", 1, null, null, Now));
    }
}
