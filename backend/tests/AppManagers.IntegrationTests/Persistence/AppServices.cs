using AppManagers.Infrastructure.Persistence;
using AppManagers.IntegrationTests.Database;
using CarWash.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Rental.Infrastructure;

namespace AppManagers.IntegrationTests.Persistence;

/// <summary>
/// Dịch vụ cơ sở dữ liệu nối như Program.cs, chạy bằng tài khoản ít quyền của app.
/// Mỗi lần gọi <see cref="RunAsync{TResult}"/> là một scope, tức một DbContext riêng như một yêu cầu HTTP.
/// </summary>
internal sealed class AppServices : IAsyncDisposable
{
    private readonly ServiceProvider _provider;

    /// <param name="replaceServices">Thay dịch vụ cho test, ví dụ người đang thao tác hay giờ cố định.</param>
    public AppServices(MigratedDatabaseFixture database, Action<IServiceCollection>? replaceServices = null)
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddAppManagersPersistence(database.AppConnectionString)
            .AddCarWashInfrastructure()
            .AddRentalInfrastructure();
        replaceServices?.Invoke(services);
        _provider = services.BuildServiceProvider();
    }

    public async Task<TResult> RunAsync<TResult>(Func<IServiceProvider, Task<TResult>> work)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await work(scope.ServiceProvider);
    }

    public ValueTask DisposeAsync() => _provider.DisposeAsync();
}
