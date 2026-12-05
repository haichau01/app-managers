using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;
using AppManagers.Shared.Records;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.IntegrationTests.Auth;

/// <summary>Đăng nhập trên PostgreSQL thật (F01, M01): đếm lần sai kể cả khi gửi song song, khoá tạm, thiết bị và phiên.</summary>
public sealed class LoginServiceTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private const string WrongPassword = "mat-khau-sai";

    private readonly AuthTestServices _auth = new(database);

    [Fact]
    public async Task CorrectPasswordOpensSessionOnNewDevice()
    {
        var username = await _auth.CreateUserAsync();
        var installationId = AuthTestServices.NewInstallationId();

        var result = await _auth.LoginAsync(username, AuthTestServices.Password, installationId);

        var (device, session) = await _auth.QueryAsync(async dbContext =>
        {
            var device = await dbContext.Set<Device>().SingleAsync(d => d.InstallationId == installationId, TestContext.Current.CancellationToken);
            var session = await dbContext.Set<UserSession>().SingleAsync(s => s.Id == result.User.SessionId, TestContext.Current.CancellationToken);
            return (device, session);
        });
        Assert.StartsWith(Device.CodePrefix, device.Code, StringComparison.Ordinal);
        Assert.Equal("Android, Chrome", device.Name);
        Assert.Equal(device.Id, session.DeviceId);
        Assert.Null(session.EndedAt);

        // Cơ sở dữ liệu chỉ có mã băm; lộ bản sao lưu cũng không dùng lại được phiên
        Assert.NotEqual(result.SessionToken, session.TokenHash);
        Assert.DoesNotContain(result.SessionToken, session.TokenHash, StringComparison.Ordinal);
    }

    // Mục 11.5: ghi đăng nhập, người làm là chính người đó, kèm máy để chủ tiệm biết đăng nhập từ đâu
    [Fact]
    public async Task SuccessfulLoginIsLoggedWithTheDevice()
    {
        var username = await _auth.CreateUserAsync();

        var result = await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());

        var log = await _auth.QueryAsync(dbContext => dbContext.Set<AuditLog>().SingleAsync(
            log => log.EntityType == "users" && log.EntityId == result.User.UserId && log.Action == "LOGIN",
            TestContext.Current.CancellationToken));
        Assert.Equal(ActorType.User, log.ActorType);
        Assert.Equal(result.User.UserId, log.UserId);
        Assert.Contains("Android, Chrome", log.NewValues, StringComparison.Ordinal);
    }

    // Mục 11.5: sai mật khẩu nhiều lần ghi một dòng khi bị khoá tạm, không ghi từng lần sai
    [Fact]
    public async Task TemporaryLockIsLoggedOnce()
    {
        var username = await _auth.CreateUserAsync();

        for (var attempt = 1; attempt <= User.MaxFailedLogins + 1; attempt++)
        {
            await LoginFailureAsync(username, WrongPassword);
        }

        var logs = await _auth.QueryAsync(dbContext => dbContext.Set<AuditLog>()
            .Where(log => log.EntityType == "users" && log.Action == "TEMPORARILY_LOCK_USER")
            .Join(dbContext.Set<User>().Where(user => user.Username == username), log => log.EntityId, user => user.Id, (log, _) => log)
            .ToListAsync(TestContext.Current.CancellationToken));
        var log = Assert.Single(logs);
        Assert.Equal(ActorType.System, log.ActorType);
        Assert.Null(log.UserId);
    }

    // T19
    [Fact]
    public async Task UsernameIgnoresLetterCase()
    {
        var username = await _auth.CreateUserAsync();

        var result = await _auth.LoginAsync($"  {username.ToUpperInvariant()} ", AuthTestServices.Password, AuthTestServices.NewInstallationId());

        Assert.Equal("Thử", result.User.FirstName);
        Assert.Equal("Nguyễn Thử", result.User.FullName);
    }

    // F01: thông báo không nói rõ sai tên hay sai mật khẩu
    [Fact]
    public async Task UnknownUsernameAndWrongPasswordGiveTheSameError()
    {
        var username = await _auth.CreateUserAsync();

        var unknownUser = await LoginFailureAsync("khongcoai", AuthTestServices.Password);
        var wrongPassword = await LoginFailureAsync(username, WrongPassword);

        Assert.Equal(LoginService.InvalidCredentialsCode, unknownUser.Code);
        Assert.Equal(unknownUser.Code, wrongPassword.Code);
        Assert.Equal(unknownUser.Message, wrongPassword.Message);
    }

    // M01: sai 5 lần liên tiếp thì khoá 15 phút; trong lúc khoá, mật khẩu đúng cũng không vào được
    [Fact]
    public async Task FifthWrongPasswordLocksForFifteenMinutes()
    {
        var username = await _auth.CreateUserAsync();
        for (var attempt = 1; attempt < User.MaxFailedLogins; attempt++)
        {
            Assert.Equal(LoginService.InvalidCredentialsCode, (await LoginFailureAsync(username, WrongPassword)).Code);
        }

        var fifth = await LoginFailureAsync(username, WrongPassword);
        var correctWhileLocked = await LoginFailureAsync(username, AuthTestServices.Password);
        _auth.Clock.Advance(User.TemporaryLockDuration);
        var afterLock = await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());

        Assert.Equal(LoginService.TemporarilyLockedCode, fifth.Code);
        Assert.Equal(LoginService.TemporarilyLockedCode, correctWhileLocked.Code);
        Assert.Equal(0, await FailedLoginCountAsync(username));
        Assert.NotNull(afterLock.SessionToken);
    }

    // T23: tên không có thật cũng bị báo khoá tạm ở lần sai thứ 5, câu báo không cho biết tên nào có thật
    [Fact]
    public async Task UnknownUsernameIsLockedLikeARealOne()
    {
        var realUser = await _auth.CreateUserAsync();
        const string unknownUser = "khong-co-nguoi-nay";

        var realFailures = new List<string>();
        var unknownFailures = new List<string>();
        for (var attempt = 1; attempt <= User.MaxFailedLogins + 1; attempt++)
        {
            realFailures.Add((await LoginFailureAsync(realUser, WrongPassword)).Code);
            unknownFailures.Add((await LoginFailureAsync(unknownUser.ToUpperInvariant(), WrongPassword)).Code);
        }

        Assert.Equal(realFailures, unknownFailures);
        Assert.Equal(LoginService.TemporarilyLockedCode, unknownFailures[User.MaxFailedLogins - 1]);
        Assert.Equal(LoginService.InvalidCredentialsCode, unknownFailures[User.MaxFailedLogins - 2]);
    }

    // Bước 6: sai 5 lần gửi cùng lúc vẫn bị khoá, không lần nào ghi đè số đếm của lần khác
    [Fact]
    public async Task ParallelWrongPasswordsAreAllCounted()
    {
        var username = await _auth.CreateUserAsync();

        var failures = await Task.WhenAll(Enumerable.Range(0, User.MaxFailedLogins).Select(_ => LoginFailureAsync(username, WrongPassword)));
        var correctAfterwards = await LoginFailureAsync(username, AuthTestServices.Password);

        Assert.Equal(User.MaxFailedLogins, await FailedLoginCountAsync(username));
        Assert.Single(failures, failure => failure.Code == LoginService.TemporarilyLockedCode);
        Assert.Equal(LoginService.TemporarilyLockedCode, correctAfterwards.Code);
    }

    // T4: "đã bị khoá" chỉ hiện khi mật khẩu đúng, người lạ không dò được tên có thật
    [Fact]
    public async Task UserLockedByOwnerIsToldOnlyWithCorrectPassword()
    {
        var username = await _auth.CreateUserAsync();
        await _auth.LockByOwnerAsync(username);

        var wrongPassword = await LoginFailureAsync(username, WrongPassword);
        var correctPassword = await LoginFailureAsync(username, AuthTestServices.Password);

        Assert.Equal(LoginService.InvalidCredentialsCode, wrongPassword.Code);
        Assert.Equal(LoginService.LockedByOwnerCode, correctPassword.Code);
    }

    // T6: người khác đăng nhập trên cùng máy thì phiên cũ kết thúc; máy giữ nguyên mã
    [Fact]
    public async Task SecondUserOnSameDeviceEndsTheFirstSession()
    {
        var firstUser = await _auth.CreateUserAsync();
        var secondUser = await _auth.CreateUserAsync();
        var installationId = AuthTestServices.NewInstallationId();

        var first = await _auth.LoginAsync(firstUser, AuthTestServices.Password, installationId);
        var second = await _auth.LoginAsync(secondUser, AuthTestServices.Password, installationId);

        Assert.Null(await _auth.AuthenticateAsync(first.SessionToken));
        Assert.Equal(second.User.UserId, (await _auth.AuthenticateAsync(second.SessionToken))?.UserId);
        Assert.Equal(1, await _auth.QueryAsync(dbContext =>
            dbContext.Set<Device>().CountAsync(device => device.InstallationId == installationId, TestContext.Current.CancellationToken)));
    }

    // Hai người khác nhau: khoá dòng người dùng không xếp hàng hai lần đăng nhập, chỉ khoá theo mã cài đặt chặn được
    [Fact]
    public async Task ParallelFirstLoginsOnOneDeviceRegisterItOnce()
    {
        var firstUser = await _auth.CreateUserAsync();
        var secondUser = await _auth.CreateUserAsync();
        var installationId = AuthTestServices.NewInstallationId();

        await Task.WhenAll(
            _auth.LoginAsync(firstUser, AuthTestServices.Password, installationId),
            _auth.LoginAsync(secondUser, AuthTestServices.Password, installationId));

        Assert.Equal(1, await _auth.QueryAsync(dbContext =>
            dbContext.Set<Device>().CountAsync(device => device.InstallationId == installationId, TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task InstallationIdIgnoresLetterCase()
    {
        var username = await _auth.CreateUserAsync();
        var installationId = AuthTestServices.NewInstallationId();

        await _auth.LoginAsync(username, AuthTestServices.Password, installationId);
        await _auth.LoginAsync(username, AuthTestServices.Password, installationId.ToUpperInvariant());

        Assert.Equal(1, await _auth.QueryAsync(dbContext =>
            dbContext.Set<Device>().CountAsync(device => device.InstallationId == installationId, TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task CorrectPasswordWithOutdatedHashIsRehashed()
    {
        var username = await _auth.CreateUserWithOutdatedHashAsync();
        var outdatedHash = await PasswordHashAsync(username);

        await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());

        Assert.NotEqual(outdatedHash, await PasswordHashAsync(username));
        await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());
    }

    [Theory]
    [InlineData("")]
    [InlineData("khong-phai-uuid")]
    public async Task InstallationIdMustBeAUuid(string installationId)
    {
        var username = await _auth.CreateUserAsync();

        var exception = await Assert.ThrowsAsync<BusinessRuleException>(() => _auth.LoginAsync(username, AuthTestServices.Password, installationId));

        Assert.Equal("INVALID_INSTALLATION_ID", exception.Code);
        Assert.Equal(0, await FailedLoginCountAsync(username));
    }

    public async ValueTask DisposeAsync() => await _auth.DisposeAsync();

    private Task<BusinessRuleException> LoginFailureAsync(string username, string password) =>
        Assert.ThrowsAsync<BusinessRuleException>(() => _auth.LoginAsync(username, password, AuthTestServices.NewInstallationId()));

    private Task<string> PasswordHashAsync(string username) =>
        _auth.QueryAsync(dbContext => dbContext.Set<User>()
            .Where(user => user.Username == username)
            .Select(user => user.PasswordHash)
            .SingleAsync(TestContext.Current.CancellationToken));

    private Task<int> FailedLoginCountAsync(string username) =>
        _auth.QueryAsync(dbContext => dbContext.Set<User>()
            .Where(user => user.Username == username)
            .Select(user => user.FailedLoginCount)
            .SingleAsync(TestContext.Current.CancellationToken));
}
