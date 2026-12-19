using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Common;

namespace AppManagers.Shared.Settings.Application;

/// <summary>
/// Lệnh reset-test-data (mục 4.7 bước 5): xoá dữ liệu thử của một module trong một transaction, đưa dãy mã về đầu.
/// Admin phải chọn module: rửa xe và phòng trọ bắt đầu dùng thật ở hai ngày khác nhau (R-Q1).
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
    /// <summary>Lần xoá của rửa xe; giữ tên không có module vì nhật ký cũ đã ghi như vậy.</summary>
    public const string ResetTestDataAction = "RESET_TEST_DATA";
    public const string ShopNotInitializedCode = "SHOP_NOT_INITIALIZED";
    public const string OpenSessionsExistCode = "OPEN_SESSIONS_EXIST";

    public const string UnknownModuleCode = "UNKNOWN_MODULE";

    /// <summary>Tên tiệm và số dòng sẽ bị xoá, để admin nhận ra đang đứng ở bộ thử hay bộ thật trước khi xác nhận.</summary>
    public async Task<TestDataResetPreview> PreviewAsync(string? moduleName, CancellationToken cancellationToken)
    {
        var shop = await shopSettings.FindViewAsync(cancellationToken)
            ?? throw ShopNotInitialized();

        var rowsToErase = await EraserOf(moduleName).CountAsync(cancellationToken);
        return new TestDataResetPreview(shop.Name, rowsToErase);
    }

    /// <returns>Số dòng đã xoá theo tên bảng.</returns>
    public Task<IReadOnlyDictionary<string, long>> ResetAsync(string? moduleName, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Khoá dòng thông tin tiệm: hai lần chạy cùng lúc thì lần sau chờ
                var shop = await shopSettings.FindForUpdateAsync(transactionToken)
                    ?? throw ShopNotInitialized();

                var now = timeProvider.GetUtcNow();
                await EnsureNobodySignedInAsync(now, transactionToken);

                var eraser = EraserOf(moduleName);
                var erasedRows = await eraser.EraseAsync(VietnamClock.DateOf(now), transactionToken);
                await codeGenerator.ResetAsync(await eraser.ListCodePrefixesAsync(transactionToken), transactionToken);

                auditLogger.Log(eraser.ResetAction, ShopSettingsAudit.ShopSettingsTable, shop.Id, null, erasedRows);
                return erasedRows;
            },
            cancellationToken);

    private ITestDataEraser EraserOf(string? moduleName) =>
        erasers.SingleOrDefault(eraser => eraser.ModuleName == moduleName)
        ?? throw new BusinessRuleException(
            BusinessRuleKind.Invalid,
            UnknownModuleCode,
            $"Ghi rõ phần cần xoá sau lệnh: {string.Join(" hoặc ", erasers.Select(eraser => eraser.ModuleName))}.");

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
