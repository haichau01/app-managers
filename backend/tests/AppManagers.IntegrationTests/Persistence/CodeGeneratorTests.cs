using AppManagers.IntegrationTests.Database;
using AppManagers.Shared.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace AppManagers.IntegrationTests.Persistence;

/// <summary>
/// Mỗi test dùng một loại mã riêng để số đầu tiên đoán trước được (cơ sở dữ liệu mới, bộ đếm bắt đầu từ 0).
/// </summary>
public sealed class CodeGeneratorTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>, IAsyncDisposable
{
    private readonly AppServices _services = new(database);

    [Fact]
    public async Task IssuesCodesInRequestedOrderWithSixDigits()
    {
        var codes = await IssueAsync(["PT", "DH", "PT"]);

        Assert.Equal(["PT000001", "DH000001", "PT000002"], codes);
    }

    [Fact]
    public async Task ParallelTransactionsNeverGetTheSameCode()
    {
        const int Transactions = 20;

        var attempts = 0;

        // Một nửa xin mã theo thứ tự ngược lại; bộ đếm vẫn khoá cùng thứ tự nên không deadlock
        var issued = await Task.WhenAll(Enumerable.Range(0, Transactions)
            .Select(index => IssueAsync(
                index % 2 == 0 ? ["PC", "TN"] : ["TN", "PC"],
                () => Interlocked.Increment(ref attempts))));

        var pcPrefixedCodes = issued.SelectMany(codes => codes).Where(code => code.StartsWith("PC", StringComparison.Ordinal)).ToList();
        Assert.Equal(Transactions, pcPrefixedCodes.Distinct().Count());
        Assert.Equal("PC000020", pcPrefixedCodes.Max());
        // UnitOfWork tự chạy lại khi deadlock; mỗi transaction chạy đúng một lần mới chứng tỏ không có deadlock
        Assert.Equal(Transactions, attempts);
    }

    // Huỷ đơn lưu tạm hay thanh toán bị từ chối không làm dãy mã hoá đơn bị khuyết (mục 4.1)
    [Fact]
    public async Task CodesOfACancelledTransactionAreIssuedAgain()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _services.RunAsync(services =>
                services.GetRequiredService<IUnitOfWork>().RunInTransactionAsync<bool>(async cancellationToken =>
                {
                    await services.GetRequiredService<ICodeGenerator>().IssueAsync(["HD"], cancellationToken);
                    throw new InvalidOperationException("Thanh toán bị từ chối");
                }, TestContext.Current.CancellationToken)));

        Assert.Equal(["HD000001"], await IssueAsync(["HD"]));
    }

    [Fact]
    public async Task UnknownPrefixIsRejected()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => IssueAsync(["XX"]));
    }

    [Fact]
    public async Task IssuingOutsideATransactionIsRejected()
    {
        await _services.RunAsync(async services =>
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                services.GetRequiredService<ICodeGenerator>().IssueAsync(["SP"], TestContext.Current.CancellationToken)));
    }

    public async ValueTask DisposeAsync() => await _services.DisposeAsync();

    private Task<IReadOnlyList<string>> IssueAsync(IReadOnlyList<string> prefixes) => IssueAsync(prefixes, onAttempt: () => { });

    private Task<IReadOnlyList<string>> IssueAsync(IReadOnlyList<string> prefixes, Action onAttempt) =>
        _services.RunAsync(services =>
            services.GetRequiredService<IUnitOfWork>().RunInTransactionAsync(
                cancellationToken =>
                {
                    onAttempt();
                    return services.GetRequiredService<ICodeGenerator>().IssueAsync(prefixes, cancellationToken);
                },
                TestContext.Current.CancellationToken));
}
