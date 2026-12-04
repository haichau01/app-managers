using AppManagers.Infrastructure.Persistence;
using AppManagers.IntegrationTests.Database;
using CarWash.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace AppManagers.IntegrationTests.Persistence;

/// <summary>
/// Dịch vụ cơ sở dữ liệu nối như Program.cs, chạy bằng tài khoản ít quyền của app.
/// Mỗi lần gọi <see cref="RunAsync{TResult}"/> là một scope, tức một DbContext riêng như một yêu cầu HTTP.
/// </summary>
internal sealed class AppServices(MigratedDatabaseFixture database) : IAsyncDisposable
{
    private readonly ServiceProvider _provider = new ServiceCollection()
        .AddLogging()
        .AddAppManagersPersistence(database.AppConnectionString)
        .AddCarWashInfrastructure()
        .BuildServiceProvider();

    public async Task<TResult> RunAsync<TResult>(Func<IServiceProvider, Task<TResult>> work)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await work(scope.ServiceProvider);
    }

    public ValueTask DisposeAsync() => _provider.DisposeAsync();
}
