using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Common;

namespace AppManagers.Shared.Settings.Application;

/// <summary>
/// Lệnh reset-test-data (mục 4.7 bước 5): xoá dữ liệu thử của mọi module trong một transaction, đưa dãy mã về đầu.
/// Giữ danh mục, hàng hoá, khách, người dùng, thiết bị, hình thức, tài khoản và nhật ký. App không có nút cho việc này.
/// </summary>
public sealed class TestDataReset(
    IUnitOfWork unitOfWork,
    IShopSettingsRepository shopSettings,
    IUserSessionRepository sessions,
    ICodeGenerator codeGenerator,
    IAuditLogger auditLogger,
    IEnumerable<ITestDataEraser> erasers,
    TimeProvider timeProvider)
{
    public const string ResetTestDataAction = "RESET_TEST_DATA";
    public const string ShopNotInitializedCode = "SHOP_NOT_INITIALIZED";
    public const string OpenSessionsExistCode = "OPEN_SESSIONS_EXIST";

    /// <summary>Tên tiệm và số dòng sẽ bị xoá, để admin nhận ra đang đứng ở bộ thử hay bộ thật trước khi xác nhận.</summary>
    public async Task<TestDataResetPreview> PreviewAsync(CancellationToken cancellationToken)
    {
        var shop = await shopSettings.FindViewAsync(cancellationToken)
            ?? throw ShopNotInitialized();

        var rowsToErase = new SortedDictionary<string, long>(StringComparer.Ordinal);
        foreach (var eraser in erasers)
        {
            foreach (var (table, count) in await eraser.CountAsync(cancellationToken))
            {
                rowsToErase[table] = count;
            }
        }

        return new TestDataResetPreview(shop.Name, rowsToErase);
    }

    /// <returns>Số dòng đã xoá theo tên bảng.</returns>
    public Task<IReadOnlyDictionary<string, long>> ResetAsync(CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Khoá dòng thông tin tiệm: hai lần chạy cùng lúc thì lần sau chờ
                var shop = await shopSettings.FindForUpdateAsync(transactionToken)
                    ?? throw ShopNotInitialized();

                var now = timeProvider.GetUtcNow();
                await EnsureNobodySignedInAsync(now, transactionToken);

                var erasedRows = new SortedDictionary<string, long>(StringComparer.Ordinal);
                foreach (var eraser in erasers)
                {
                    foreach (var (table, count) in await eraser.EraseAsync(VietnamClock.DateOf(now), transactionToken))
                    {
                        erasedRows[table] = count;
                    }

                    await codeGenerator.ResetAsync(await eraser.ListCodePrefixesAsync(transactionToken), transactionToken);
                }

                auditLogger.Log(ResetTestDataAction, ShopSettingsAudit.ShopSettingsTable, shop.Id, null, erasedRows);
                return (IReadOnlyDictionary<string, long>)erasedRows;
            },
            cancellationToken);

    private static BusinessRuleException ShopNotInitialized() =>
        new(BusinessRuleKind.NotFound, ShopNotInitializedCode, "Chưa khởi tạo tiệm, không có dữ liệu thử để xoá.");

    // Mục 4.7: mọi điện thoại đồng bộ hết và đăng xuất trước. Không còn phiên chưa chắc máy đã hết đơn chờ (phiên có thể
    // kết thúc mà người bán không tự đăng xuất); đơn bán thử gửi lên sau khi xoá thì vào Chờ xử lý (4.10 quy tắc 5)
    private async Task EnsureNobodySignedInAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var usernames = await sessions.ListUsernamesWithOpenSessionsAsync(now, cancellationToken);
        if (usernames.Count == 0)
        {
            return;
        }

        throw new BusinessRuleException(
            BusinessRuleKind.Conflict,
            OpenSessionsExistCode,
            $"Còn người đăng nhập: {string.Join(", ", usernames)}. Đồng bộ hết đơn và đăng xuất trên mọi máy rồi chạy lại.");
    }
}

public sealed record TestDataResetPreview(string ShopName, IReadOnlyDictionary<string, long> RowsToErase);
