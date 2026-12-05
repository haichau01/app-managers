using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;
using AppManagers.Shared.Records;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.IntegrationTests.Auth;

/// <summary>Đổi mật khẩu (F01) và đặt lại mật khẩu (mục 16.6): mật khẩu mới dùng được, mọi phiên cũ kết thúc (mục 9.3).</summary>
public sealed class PasswordServiceTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string NewPassword = "mat-khau-moi-123";

    private readonly AuthTestServices _auth = new(database);

    [Fact]
    public async Task ChangedPasswordEndsEverySessionAndReplacesTheOldOne()
    {
        var username = await _auth.CreateUserAsync();
        var phone = await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());
        var computer = await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());

        await _auth.ChangeOwnPasswordAsync(phone.User.UserId, AuthTestServices.Password, NewPassword);

        Assert.Null(await _auth.AuthenticateAsync(phone.SessionToken));
        Assert.Null(await _auth.AuthenticateAsync(computer.SessionToken));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId()));
        Assert.NotNull(await _auth.LoginAsync(username, NewPassword, AuthTestServices.NewInstallationId()));
        Assert.Equal(1, await AuditLogCountAsync(phone.User.UserId, "CHANGE_PASSWORD"));
    }

    [Fact]
    public async Task WrongCurrentPasswordChangesNothing()
    {
        var username = await _auth.CreateUserAsync();
        var login = await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());

        var exception = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _auth.ChangeOwnPasswordAsync(login.User.UserId, "mat-khau-sai", NewPassword));

        Assert.Equal(PasswordService.CurrentPasswordWrongCode, exception.Code);
        Assert.NotNull(await _auth.AuthenticateAsync(login.SessionToken));
        Assert.Equal(0, await AuditLogCountAsync(login.User.UserId, "CHANGE_PASSWORD"));
    }

    // T22: sai mật khẩu hiện tại tính vào 5 lần sai; bị khoá thì đăng nhập ở máy khác cũng phải chờ
    [Fact]
    public async Task FifthWrongCurrentPasswordLocksTheAccount()
    {
        var username = await _auth.CreateUserAsync();
        var login = await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());

        var codes = new List<string>();
        for (var attempt = 1; attempt <= User.MaxFailedLogins; attempt++)
        {
            var exception = await Assert.ThrowsAsync<BusinessRuleException>(() =>
                _auth.ChangeOwnPasswordAsync(login.User.UserId, "mat-khau-sai", NewPassword));
            codes.Add(exception.Code);
        }

        var correctWhileLocked = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _auth.ChangeOwnPasswordAsync(login.User.UserId, AuthTestServices.Password, NewPassword));
        var loginWhileLocked = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId()));

        Assert.Equal(PasswordService.CurrentPasswordWrongCode, codes[User.MaxFailedLogins - 2]);
        Assert.Equal(LoginService.TemporarilyLockedCode, codes[User.MaxFailedLogins - 1]);
        Assert.Equal(LoginService.TemporarilyLockedCode, correctWhileLocked.Code);
        Assert.Equal(LoginService.TemporarilyLockedCode, loginWhileLocked.Code);
        // Mục 11.5: lần sai làm khoá tạm được ghi một lần, do app tự khoá
        Assert.Equal(1, await AuditLogCountAsync(login.User.UserId, "TEMPORARILY_LOCK_USER"));
    }

    [Fact]
    public async Task CorrectCurrentPasswordResetsTheFailedCount()
    {
        var username = await _auth.CreateUserAsync();
        var login = await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());
        await Assert.ThrowsAsync<BusinessRuleException>(() => _auth.ChangeOwnPasswordAsync(login.User.UserId, "mat-khau-sai", NewPassword));

        await _auth.ChangeOwnPasswordAsync(login.User.UserId, AuthTestServices.Password, NewPassword);

        Assert.Equal(0, await _auth.QueryAsync(dbContext => dbContext.Set<User>()
            .Where(user => user.Username == username)
            .Select(user => user.FailedLoginCount)
            .SingleAsync(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task OverlongCurrentPasswordIsWrong()
    {
        var username = await _auth.CreateUserAsync();
        var login = await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());

        var exception = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _auth.ChangeOwnPasswordAsync(login.User.UserId, new string('a', User.MaxPasswordLength + 1), NewPassword));

        Assert.Equal(PasswordService.CurrentPasswordWrongCode, exception.Code);
    }

    [Fact]
    public async Task NewPasswordMustFollowTheLengthRule()
    {
        var username = await _auth.CreateUserAsync();
        var login = await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());

        var exception = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _auth.ChangeOwnPasswordAsync(login.User.UserId, AuthTestServices.Password, "1234567"));

        Assert.Equal("PASSWORD_TOO_SHORT", exception.Code);
    }

    // Mục 9.3: đặt lại mật khẩu thì số lần sai về 0 và xoá khoá tạm
    [Fact]
    public async Task ResetPasswordUnlocksAndEndsSessions()
    {
        var username = await _auth.CreateUserAsync();
        var login = await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());
        for (var attempt = 0; attempt < User.MaxFailedLogins; attempt++)
        {
            await Assert.ThrowsAsync<BusinessRuleException>(() => _auth.LoginAsync(username, "mat-khau-sai", AuthTestServices.NewInstallationId()));
        }

        await _auth.ResetPasswordAsync(username.ToUpperInvariant(), NewPassword);

        Assert.Null(await _auth.AuthenticateAsync(login.SessionToken));
        Assert.NotNull(await _auth.LoginAsync(username, NewPassword, AuthTestServices.NewInstallationId()));
        Assert.Equal(1, await _auth.QueryAsync(dbContext => dbContext.Set<AuditLog>().CountAsync(
            log => log.EntityId == login.User.UserId && log.Action == "RESET_PASSWORD" && log.ActorType == ActorType.Admin,
            TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task ResetPasswordOfUnknownUserIsRejected()
    {
        var exception = await Assert.ThrowsAsync<BusinessRuleException>(() => _auth.ResetPasswordAsync("khongcoai", NewPassword));

        Assert.Equal("USER_NOT_FOUND", exception.Code);
    }

    public async ValueTask DisposeAsync() => await _auth.DisposeAsync();

    private Task<int> AuditLogCountAsync(long userId, string action) =>
        _auth.QueryAsync(dbContext => dbContext.Set<AuditLog>().CountAsync(
            log => log.EntityType == "users" && log.EntityId == userId && log.Action == action,
            TestContext.Current.CancellationToken));
}
