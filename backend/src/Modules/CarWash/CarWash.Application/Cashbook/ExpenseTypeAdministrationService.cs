using AppManagers.Shared.Abstractions;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;

namespace CarWash.Application.Cashbook;

/// <summary>Chủ tiệm quản lý loại chi ở M20, thêm nhanh ở M14 (F52). Tên trùng do chỉ mục không trùng chặn.</summary>
public sealed class ExpenseTypeAdministrationService(
    IUnitOfWork unitOfWork,
    CashbookSettingsLock settingsLock,
    IExpenseTypeRepository expenseTypes,
    ICashbookQueries cashbookQueries,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    // Mục 9.5. Không có loại mua hàng để bán: hàng đó ghi bằng phiếu nhập, báo cáo tự chia theo danh mục
    private static readonly string[] DefaultNames =
        ["Tiền điện", "Tiền nước", "Trả lương", "Ăn uống, đi chợ", "Nguyên liệu rửa xe", "Chi khác"];

    /// <summary>Tiệm chưa có loại chi nào thì tạo luôn bộ ban đầu, như hình thức thanh toán.</summary>
    public async Task<IReadOnlyList<ExpenseTypeSummary>> ListAsync(CancellationToken cancellationToken)
    {
        var types = await cashbookQueries.ListExpenseTypesAsync(cancellationToken);
        if (types.Count > 0)
        {
            return types;
        }

        await unitOfWork.RunInTransactionAsync(AddDefaultsAsync, cancellationToken);
        return await cashbookQueries.ListExpenseTypesAsync(cancellationToken);
    }

    /// <returns>Id của loại chi mới.</returns>
    public Task<long> CreateAsync(string name, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await settingsLock.LockAsync(BusinessLine.CarWash, transactionToken);
                var type = ExpenseType.Create(name, timeProvider.GetUtcNow());
                expenseTypes.Add(type);

                // Lưu để có id ghi vào nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                auditLogger.Log(CashbookAudit.CreateExpenseTypeAction, CashbookAudit.ExpenseTypesTable, type.Id, null, AuditSnapshot.Of(type));
                return type.Id;
            },
            cancellationToken);

    public Task RenameAsync(long expenseTypeId, string name, CancellationToken cancellationToken) =>
        ChangeAsync(expenseTypeId, (type, now) => type.Rename(name, now), cancellationToken);

    public Task DeactivateAsync(long expenseTypeId, CancellationToken cancellationToken) =>
        ChangeAsync(expenseTypeId, (type, now) => type.Deactivate(now), cancellationToken);

    public Task ActivateAsync(long expenseTypeId, CancellationToken cancellationToken) =>
        ChangeAsync(expenseTypeId, (type, now) => type.Activate(now), cancellationToken);

    private Task ChangeAsync(long expenseTypeId, Action<ExpenseType, DateTimeOffset> change, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await settingsLock.LockAsync(BusinessLine.CarWash, transactionToken);
                var type = await expenseTypes.FindForChangeAsync(expenseTypeId, transactionToken) ?? throw CashbookErrors.ExpenseTypeNotFound();
                var before = AuditSnapshot.Of(type);

                change(type, timeProvider.GetUtcNow());

                var after = AuditSnapshot.Of(type);
                if (before != after)
                {
                    auditLogger.Log(CashbookAudit.UpdateExpenseTypeAction, CashbookAudit.ExpenseTypesTable, type.Id, before, after);
                }
            },
            cancellationToken);

    private async Task AddDefaultsAsync(CancellationToken transactionToken)
    {
        // Khoá rồi mới xem: hai máy cùng mở màn không tạo hai bộ
        await settingsLock.LockAsync(BusinessLine.CarWash, transactionToken);
        if ((await cashbookQueries.ListExpenseTypesAsync(transactionToken)).Count > 0)
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        foreach (var name in DefaultNames)
        {
            expenseTypes.Add(ExpenseType.Create(name, now));
        }
    }

    private sealed record AuditSnapshot(string Name, bool IsActive)
    {
        public static AuditSnapshot Of(ExpenseType type) => new(type.Name, type.IsActive);
    }
}
