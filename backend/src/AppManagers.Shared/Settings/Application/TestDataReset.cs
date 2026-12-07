using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Common;

namespace AppManagers.Shared.Settings.Application;

/// <summary>
/// Lệnh reset-test-data (mục 4.7 bước 5): xoá dữ liệu thử của mọi module trong một transaction, đưa dãy mã về đầu.
/// Giữ thư mục, sản phẩm, khách, người dùng, thiết bị, hình thức, tài khoản và nhật ký. App không có nút cho việc này.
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

    /// <returns>Số dòng đã xoá theo tên bảng.</returns>
    public Task<IReadOnlyDictionary<string, long>> ResetAsync(CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Khoá dòng thông tin tiệm: hai lần chạy cùng lúc thì lần sau chờ
                var shop = await shopSettings.FindForUpdateAsync(transactionToken)
                    ?? throw new BusinessRuleException(BusinessRuleKind.NotFound, ShopNotInitializedCode, "Chưa khởi tạo tiệm, không có dữ liệu thử để xoá.");

                var now = timeProvider.GetUtcNow();
                await EnsureNobodySignedInAsync(now, transactionToken);

                var erasedRows = new SortedDictionary<string, long>(StringComparer.Ordinal);
                foreach (var eraser in erasers)
                {
                    foreach (var (table, count) in await eraser.EraseAsync(VietnamClock.DateOf(now), transactionToken))
                    {
                        erasedRows[table] = count;
                    }

                    await codeGenerator.ResetAsync(eraser.CodePrefixes, transactionToken);
                }

                auditLogger.Log(ResetTestDataAction, ShopSettingsAudit.ShopSettingsTable, shop.Id, null, erasedRows);
                return (IReadOnlyDictionary<string, long>)erasedRows;
            },
            cancellationToken);

    // Mục 4.7: mọi điện thoại đồng bộ hết và đăng xuất trước. Đăng xuất bị chặn khi còn đơn chờ đồng bộ,
    // nên không còn phiên nghĩa là không còn đơn nào sẽ gửi lên sau khi xoá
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
