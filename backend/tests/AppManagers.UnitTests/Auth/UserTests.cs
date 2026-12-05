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
        var owner = User.CreateOwner(username, "Nguyễn Văn", "Lan", "hash", Now);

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
        var exception = Assert.Throws<BusinessRuleException>(() => User.CreateOwner(username, "Nguyễn Văn", "Lan", "hash", Now));

        Assert.Equal("INVALID_USERNAME", exception.Code);
    }

    // Mục 9.3 (1.15): ho_dem không bắt buộc, ten_rieng bắt buộc, mỗi trường tối đa 50 ký tự
    [Fact]
    public void NamesAreTrimmedAndJoinedAsLastNameThenFirstName()
    {
        var owner = User.CreateOwner("chutiem", "  Nguyễn Văn ", "  Lan ", "hash", Now);

        Assert.Equal("Nguyễn Văn", owner.LastName);
        Assert.Equal("Lan", owner.FirstName);
        Assert.Equal("Nguyễn Văn Lan", owner.FullName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankLastNameIsStoredAsNullAndFullNameIsTheFirstName(string? lastName)
    {
        var owner = User.CreateOwner("chutiem", lastName, "Lan", "hash", Now);

        Assert.Null(owner.LastName);
        Assert.Equal("Lan", owner.FullName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void FirstNameIsRequired(string firstName)
    {
        var exception = Assert.Throws<BusinessRuleException>(() => User.CreateOwner("chutiem", "Nguyễn", firstName, "hash", Now));

        Assert.Equal(NameRules.InvalidNameCode, exception.Code);
    }

    [Fact]
    public void EachNamePartIsAtMost50Characters()
    {
        var fiftyCharacters = new string('a', 50);
        var owner = User.CreateOwner("chutiem", fiftyCharacters, fiftyCharacters, "hash", Now);
        Assert.Equal(fiftyCharacters, owner.FirstName);

        var tooLongLastName = Assert.Throws<BusinessRuleException>(
            () => User.CreateOwner("chutiem", new string('a', 51), "Lan", "hash", Now));
        var tooLongFirstName = Assert.Throws<BusinessRuleException>(
            () => User.CreateOwner("chutiem", "Nguyễn", new string('a', 51), "hash", Now));

        Assert.Equal(NameRules.InvalidNameCode, tooLongLastName.Code);
        Assert.Equal(NameRules.InvalidNameCode, tooLongFirstName.Code);
    }

    [Fact]
    public void PasswordNeedsAtLeast8Characters()
    {
        User.EnsurePasswordAllowed("12345678");

        var exception = Assert.Throws<BusinessRuleException>(() => User.EnsurePasswordAllowed("1234567"));
        Assert.Equal("PASSWORD_TOO_SHORT", exception.Code);
    }

    [Fact]
    public void PasswordIsAtMost128Characters()
    {
        User.EnsurePasswordAllowed(new string('a', 128));

        var exception = Assert.Throws<BusinessRuleException>(() => User.EnsurePasswordAllowed(new string('a', 129)));
        Assert.Equal("PASSWORD_TOO_LONG", exception.Code);
    }

    // T19: tên đăng nhập không phân biệt hoa thường, lưu chữ thường
    [Fact]
    public void UsernameIsStoredInLowerCaseWithoutSurroundingSpaces()
    {
        var owner = User.CreateOwner("  ChuTiem ", "Nguyễn Văn", "Lan", "hash", Now);

        Assert.Equal("chutiem", owner.Username);
        Assert.Equal("chutiem", User.NormalizeUsername("CHUTIEM"));
    }

    // M01: sai 5 lần liên tiếp thì khoá 15 phút
    [Fact]
    public void FourFailedLoginsDoNotLock()
    {
        var user = NewOwner();

        FailLogin(user, times: 4);

        Assert.Equal(4, user.FailedLoginCount);
        Assert.False(user.IsTemporarilyLocked(Now));
    }

    [Fact]
    public void FifthFailedLoginLocksFor15Minutes()
    {
        var user = NewOwner();

        FailLogin(user, times: 5);

        Assert.Equal(Now + TimeSpan.FromMinutes(15), user.LockedUntil);
        Assert.True(user.IsTemporarilyLocked(Now + TimeSpan.FromMinutes(14)));
        Assert.False(user.IsTemporarilyLocked(Now + TimeSpan.FromMinutes(15)));
    }

    [Fact]
    public void SuccessfulLoginResetsTheFailedCount()
    {
        var user = NewOwner();
        FailLogin(user, times: 4);

        user.RecordSuccessfulLogin(Now);
        FailLogin(user, times: 4);

        Assert.Equal(4, user.FailedLoginCount);
        Assert.False(user.IsTemporarilyLocked(Now));
    }

    // Mục 9.3: số lần sai về 0 khi hết khoá tạm
    [Fact]
    public void FailedLoginAfterTheLockExpiresStartsCountingFromOne()
    {
        var user = NewOwner();
        FailLogin(user, times: 5);

        user.RecordFailedLogin(Now + TimeSpan.FromMinutes(15));

        Assert.Equal(1, user.FailedLoginCount);
        Assert.Null(user.LockedUntil);
    }

    // Mục 9.3: đặt lại mật khẩu thì số lần sai về 0 và xoá khoá tạm
    [Fact]
    public void ResetPasswordClearsTheTemporaryLock()
    {
        var user = NewOwner();
        FailLogin(user, times: 5);

        user.ResetPassword("new-hash", Now);

        Assert.Equal("new-hash", user.PasswordHash);
        Assert.Equal(0, user.FailedLoginCount);
        Assert.False(user.IsTemporarilyLocked(Now));
    }

    private static User NewOwner() => User.CreateOwner("chutiem", "Nguyễn Văn", "Lan", "hash", Now);

    private static void FailLogin(User user, int times)
    {
        for (var attempt = 0; attempt < times; attempt++)
        {
            user.RecordFailedLogin(Now);
        }
    }

    // M20: chủ tiệm thêm người dùng với vai trò chọn
    [Fact]
    public void CreatedCashierIsActive()
    {
        var cashier = User.Create("thungan", null, "Bình", "hash", UserRole.Cashier, Now);

        Assert.Equal(UserRole.Cashier, cashier.Role);
        Assert.Equal(UserStatus.Active, cashier.Status);
        Assert.False(cashier.IsActiveOwner);
    }

    // T28: sửa chỉ đổi họ tên và vai trò
    [Fact]
    public void UpdateChangesNamesAndRoleButNotUsername()
    {
        var user = User.Create("thungan", null, "Bình", "hash", UserRole.Cashier, Now);
        var later = Now + TimeSpan.FromHours(1);

        user.Update(" Trần ", " An ", UserRole.Owner, later);

        Assert.Equal("thungan", user.Username);
        Assert.Equal("Trần An", user.FullName);
        Assert.Equal(UserRole.Owner, user.Role);
        Assert.Equal(later, user.UpdatedAt);
    }

    [Fact]
    public void RejectedUpdateChangesNothing()
    {
        var user = User.Create("thungan", "Trần", "Bình", "hash", UserRole.Cashier, Now);

        Assert.Throws<BusinessRuleException>(() => user.Update("Lê", " ", UserRole.Owner, Now));

        Assert.Equal("Trần Bình", user.FullName);
        Assert.Equal(UserRole.Cashier, user.Role);
    }

    [Fact]
    public void LockedOwnerIsNoLongerAnActiveOwner()
    {
        var owner = User.CreateOwner("chutiem", null, "Lan", "hash", Now);

        owner.Lock(Now);

        Assert.True(owner.IsLockedByOwner);
        Assert.False(owner.IsActiveOwner);
    }

    // Mở khoá là việc của chủ tiệm; khoá tạm vì sai 5 lần vẫn chạy theo giờ của nó (M01)
    [Fact]
    public void UnlockKeepsTheTemporaryLockFromWrongPasswords()
    {
        var user = User.Create("thungan", null, "Bình", "hash", UserRole.Cashier, Now);
        for (var attempt = 0; attempt < User.MaxFailedLogins; attempt++)
        {
            user.RecordFailedLogin(Now);
        }

        user.Lock(Now);
        user.Unlock(Now);

        Assert.False(user.IsLockedByOwner);
        Assert.True(user.IsTemporarilyLocked(Now));
    }
}
