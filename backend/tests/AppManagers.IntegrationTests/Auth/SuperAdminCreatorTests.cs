using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.IntegrationTests.Auth;

/// <summary>Lệnh create-super-admin (mục 2.1, 16.6): đúng một tài khoản cấp cao nhất, trên PostgreSQL thật.</summary>
public sealed class SuperAdminCreatorTests(PostgreSqlFixture postgreSql)
{
    [Fact]
    public async Task CreatesTheSuperAdminWhoCanLogIn()
    {
        await using var auth = await FreshAuthAsync();

        await CreateAsync(auth, "capcaonhat");

        var login = await auth.LoginAsync("capcaonhat", AuthTestServices.Password, AuthTestServices.NewInstallationId());
        Assert.Equal(UserRole.SuperAdmin, login.User.Role);
    }

    [Fact]
    public async Task SecondSuperAdminIsRefused()
    {
        await using var auth = await FreshAuthAsync();
        await CreateAsync(auth, "capcaonhat");

        var exception = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(auth, "capcaonhat2"));

        Assert.Equal(SuperAdminCreator.SuperAdminExistsCode, exception.Code);
    }

    // Hai lần chạy lệnh cùng lúc: chỉ mục ux_users_super_admin chặn lần sau, báo cùng câu như khi đã có
    [Fact]
    public async Task ParallelCreatesLeaveExactlyOneSuperAdmin()
    {
        await using var auth = await FreshAuthAsync();

        var outcomes = await Task.WhenAll(Enumerable.Range(0, 4).Select(index => CaptureCodeAsync(() => CreateAsync(auth, $"capcaonhat{index}"))));

        Assert.Equal(1, outcomes.Count(code => code is null));
        Assert.All(outcomes.Where(code => code is not null), code => Assert.Equal(SuperAdminCreator.SuperAdminExistsCode, code));
        Assert.Equal(1, await auth.QueryAsync(dbContext =>
            dbContext.Set<User>().CountAsync(user => user.Role == UserRole.SuperAdmin, TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task TakenUsernameIsRefused()
    {
        await using var auth = await FreshAuthAsync();
        var owner = await auth.CreateUserAsync();

        var exception = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(auth, owner));

        Assert.Equal(UserErrors.UsernameTakenCode, exception.Code);
    }

    // Mỗi test một cơ sở dữ liệu: cả cơ sở dữ liệu chỉ có được một cấp cao nhất
    private async Task<AuthTestServices> FreshAuthAsync()
    {
        var database = new MigratedDatabaseFixture(postgreSql);
        await database.InitializeAsync();
        return new AuthTestServices(database);
    }

    private static Task CreateAsync(AuthTestServices auth, string username) =>
        auth.UseAsync<SuperAdminCreator>(creator =>
            creator.CreateAsync(new CreateSuperAdminRequest(username, null, "Hải", AuthTestServices.Password), TestContext.Current.CancellationToken));

    private static async Task<string?> CaptureCodeAsync(Func<Task> work)
    {
        try
        {
            await work();
            return null;
        }
        catch (BusinessRuleException exception)
        {
            return exception.Code;
        }
    }
}
