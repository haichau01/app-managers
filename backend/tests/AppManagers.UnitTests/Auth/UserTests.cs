using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;

namespace AppManagers.UnitTests.Auth;

public sealed class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 1, 0, 0, TimeSpan.Zero);

    // M20: tên đăng nhập 4–30 ký tự, không dấu
    [Theory]
    [InlineData("chu1")]
    [InlineData("chu.tiem_hai-chau")]
    [InlineData("abcdefghijklmnopqrstuvwxyz1234")]
    public void OwnerAcceptsUsernameOf4To30CharactersWithoutDiacritics(string username)
    {
        var owner = User.CreateOwner(username, "Chủ tiệm", "hash", Now);

        Assert.Equal(username, owner.Username);
        Assert.Equal(UserRole.Owner, owner.Role);
        Assert.Equal(UserStatus.Active, owner.Status);
    }

    [Theory]
    [InlineData("chu")]
    [InlineData("abcdefghijklmnopqrstuvwxyz12345")]
    [InlineData("chủtiệm")]
    [InlineData("chu tiem")]
    public void OwnerRejectsOtherUsernames(string username)
    {
        var exception = Assert.Throws<BusinessRuleException>(() => User.CreateOwner(username, "Chủ tiệm", "hash", Now));

        Assert.Equal("INVALID_USERNAME", exception.Code);
    }

    [Fact]
    public void DisplayNameIsTrimmedAndRequired()
    {
        Assert.Equal("Chủ tiệm", User.CreateOwner("chutiem", "  Chủ tiệm  ", "hash", Now).DisplayName);

        var exception = Assert.Throws<BusinessRuleException>(() => User.CreateOwner("chutiem", "   ", "hash", Now));
        Assert.Equal(NameRules.InvalidNameCode, exception.Code);
    }

    [Fact]
    public void PasswordNeedsAtLeast8Characters()
    {
        User.EnsurePasswordAllowed("12345678");

        var exception = Assert.Throws<BusinessRuleException>(() => User.EnsurePasswordAllowed("1234567"));
        Assert.Equal("PASSWORD_TOO_SHORT", exception.Code);
    }
}
