using AppManagers.Host.Commands;
using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Security;
using AppManagers.IntegrationTests.Database;
using AppManagers.IntegrationTests.Persistence;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AppManagers.IntegrationTests.Auth;

/// <summary>Dịch vụ đăng nhập nối như Program.cs, với đồng hồ test chỉnh được để thử khoá 15 phút, phiên 30 ngày.</summary>
internal sealed class AuthTestServices : IAsyncDisposable
{
    public const string Password = "mat-khau-dung";

    private readonly AppServices _services;

    public AuthTestServices(MigratedDatabaseFixture database)
    {
        _services = new AppServices(database, services => services
            .AddSingleton<TimeProvider>(Clock)
            .AddAppManagersSecurity()
            .AddScoped<LoginService>()
            .AddSingleton<UnknownUsernameAttempts>()
            .AddScoped<SessionService>()
            .AddScoped<PasswordService>()
            .AddScoped<UserAdministrationService>()
            .AddScoped<SuperAdminCreator>()

            // Nhật ký cần người làm; đặt lại mật khẩu là việc của admin trên máy chủ
            .AddSingleton<ICurrentUser>(new AdminCurrentUser()));
    }

    public TestClock Clock { get; } = new(new DateTimeOffset(2026, 12, 5, 2, 0, 0, TimeSpan.Zero));

    /// <summary>Người dùng mới, tên riêng cho từng test vì các test trong lớp dùng chung cơ sở dữ liệu.</summary>
    public Task<string> CreateUserAsync() =>
        CreateUserWithHashAsync(services => services.GetRequiredService<IPasswordHasher>().Hash(Password));

    /// <summary>Người dùng có mã băm ít vòng hơn mức hiện tại, như mã băm tạo trước khi tăng độ khó.</summary>
    public Task<string> CreateUserWithOutdatedHashAsync() =>
        CreateUserWithHashAsync(_ => new PasswordHasher<User>(Options.Create(new PasswordHasherOptions { IterationCount = 1_000 }))
            .HashPassword(user: null!, Password));

    private Task<string> CreateUserWithHashAsync(Func<IServiceProvider, string> hashPassword) =>
        _services.RunAsync(async services =>
        {
            var username = $"user{Guid.NewGuid():N}"[..20];
            var passwordHash = hashPassword(services);
            var unitOfWork = services.GetRequiredService<IUnitOfWork>();
            await unitOfWork.RunInTransactionAsync(
                _ =>
                {
                    services.GetRequiredService<IUserRepository>().Add(User.CreateOwner(username, lastName: "Nguyễn", firstName: "Thử", passwordHash, Clock.GetUtcNow()));
                    return Task.CompletedTask;
                },
                TestContext.Current.CancellationToken);
            return username;
        });

    public Task<LoginResult> LoginAsync(string username, string password, string installationId) =>
        _services.RunAsync(services => services.GetRequiredService<LoginService>()
            .LoginAsync(new LoginRequest(username, password, installationId, "Android, Chrome"), TestContext.Current.CancellationToken));

    public Task<SignedInUser?> AuthenticateAsync(string token) =>
        _services.RunAsync(services => services.GetRequiredService<SessionService>()
            .AuthenticateAsync(token, TestContext.Current.CancellationToken));

    public Task LogoutAsync(long sessionId) =>
        _services.RunAsync(async services =>
        {
            await services.GetRequiredService<SessionService>().LogoutAsync(sessionId, TestContext.Current.CancellationToken);
            return true;
        });

    public Task ChangeOwnPasswordAsync(long userId, string currentPassword, string newPassword) =>
        _services.RunAsync(async services =>
        {
            await services.GetRequiredService<PasswordService>()
                .ChangeOwnPasswordAsync(userId, currentPassword, newPassword, TestContext.Current.CancellationToken);
            return true;
        });

    public Task ResetPasswordAsync(string username, string newPassword) =>
        _services.RunAsync(async services =>
        {
            await services.GetRequiredService<PasswordService>().ResetPasswordAsync(username, newPassword, TestContext.Current.CancellationToken);
            return true;
        });

    /// <summary>Chạy một việc với dịch vụ trong scope riêng, như một yêu cầu HTTP.</summary>
    public Task UseAsync<TService>(Func<TService, Task> work)
        where TService : notnull =>
        _services.RunAsync(async services =>
        {
            await work(services.GetRequiredService<TService>());
            return true;
        });

    public Task<long> FindUserIdAsync(string username) =>
        QueryAsync(dbContext => dbContext.Set<User>().Where(user => user.Username == username).Select(user => user.Id).SingleAsync(TestContext.Current.CancellationToken));

    public Task<TResult> QueryAsync<TResult>(Func<AppDbContext, Task<TResult>> query) =>
        _services.RunAsync(services => query(services.GetRequiredService<AppDbContext>()));

    public Task LockByOwnerAsync(string username) =>
        QueryAsync(dbContext => dbContext.Database.ExecuteSqlAsync(
            $"UPDATE users SET status = 'LOCKED' WHERE username = {username}",
            TestContext.Current.CancellationToken));

    /// <summary>Đổi vai trò bằng câu lệnh trực tiếp, để thử quyền của thu ngân.</summary>
    public Task MakeCashierAsync(string username) => SetRoleAsync(username, UserRole.Cashier);

    /// <summary>Cấp cao nhất chỉ có một trong mỗi cơ sở dữ liệu: test dùng vai trò này cần cơ sở dữ liệu riêng.</summary>
    public Task SetRoleAsync(string username, UserRole role)
    {
        var databaseRole = EnumDatabaseValues.From(role);
        return QueryAsync(dbContext => dbContext.Database.ExecuteSqlAsync(
            $"UPDATE users SET role = {databaseRole} WHERE username = {username}",
            TestContext.Current.CancellationToken));
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    public static string NewInstallationId() => Guid.NewGuid().ToString();
}

internal sealed class TestClock(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan duration) => _now += duration;
}
