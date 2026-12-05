using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.IntegrationTests.Auth;

/// <summary>Kiểm tra phiên của từng yêu cầu (mục 9.3 phien_dang_nhap): đăng xuất, quá 30 ngày, người dùng bị khoá.</summary>
public sealed class SessionServiceTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private readonly AuthTestServices _auth = new(database);

    [Fact]
    public async Task TokenFromLoginIdentifiesTheUser()
    {
        var login = await LoginNewUserAsync();

        var signedIn = await _auth.AuthenticateAsync(login.SessionToken);

        Assert.Equal(login.User, signedIn);
        Assert.Equal(UserRole.Owner, signedIn?.Role);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ma-phien-khong-co")]
    public async Task UnknownTokenIsRejected(string token)
    {
        Assert.Null(await _auth.AuthenticateAsync(token));
    }

    [Fact]
    public async Task LogoutEndsTheSession()
    {
        var login = await LoginNewUserAsync();

        await _auth.LogoutAsync(login.User.SessionId);

        Assert.Null(await _auth.AuthenticateAsync(login.SessionToken));
    }

    // Mục 9.3: quá 30 ngày không dùng thì hết hạn; dùng trong 30 ngày thì hạn tính lại từ lần dùng đó
    [Fact]
    public async Task SessionExpiresAfterThirtyDaysWithoutUse()
    {
        var login = await LoginNewUserAsync();

        _auth.Clock.Advance(UserSession.IdleLimit - TimeSpan.FromMinutes(1));
        var usedBeforeExpiry = await _auth.AuthenticateAsync(login.SessionToken);
        _auth.Clock.Advance(UserSession.IdleLimit - TimeSpan.FromMinutes(1));
        var stillValid = await _auth.AuthenticateAsync(login.SessionToken);
        _auth.Clock.Advance(UserSession.IdleLimit);
        var expired = await _auth.AuthenticateAsync(login.SessionToken);

        Assert.NotNull(usedBeforeExpiry);
        Assert.NotNull(stillValid);
        Assert.Null(expired);
    }

    [Fact]
    public async Task LockedUserLosesTheSession()
    {
        var username = await _auth.CreateUserAsync();
        var login = await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());

        await _auth.LockByOwnerAsync(username);

        Assert.Null(await _auth.AuthenticateAsync(login.SessionToken));
    }

    [Fact]
    public async Task LastUseIsNotWrittenOnEveryRequest()
    {
        var login = await LoginNewUserAsync();

        _auth.Clock.Advance(TimeSpan.FromMinutes(1));
        await _auth.AuthenticateAsync(login.SessionToken);
        var afterOneMinute = await LastUsedAtAsync(login.User.SessionId);
        _auth.Clock.Advance(TimeSpan.FromMinutes(5));
        await _auth.AuthenticateAsync(login.SessionToken);
        var afterSixMinutes = await LastUsedAtAsync(login.User.SessionId);

        Assert.Equal(_auth.Clock.GetUtcNow() - TimeSpan.FromMinutes(6), afterOneMinute);
        Assert.Equal(_auth.Clock.GetUtcNow(), afterSixMinutes);
    }

    public async ValueTask DisposeAsync() => await _auth.DisposeAsync();

    private async Task<Shared.Auth.Application.LoginResult> LoginNewUserAsync()
    {
        var username = await _auth.CreateUserAsync();
        return await _auth.LoginAsync(username, AuthTestServices.Password, AuthTestServices.NewInstallationId());
    }

    private Task<DateTimeOffset> LastUsedAtAsync(long sessionId) =>
        _auth.QueryAsync(dbContext => dbContext.Set<UserSession>()
            .Where(session => session.Id == sessionId)
            .Select(session => session.LastUsedAt)
            .SingleAsync(TestContext.Current.CancellationToken));
}
