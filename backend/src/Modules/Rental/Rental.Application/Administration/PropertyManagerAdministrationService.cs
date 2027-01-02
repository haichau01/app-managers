using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using Rental.Application.Abstractions;
using Rental.Application.Records;
using Rental.Domain.Access;
using Rental.Domain.Common;

namespace Rental.Application.Administration;

/// <summary>
/// Tài khoản quản lý khu và giao khu cho chủ tiệm (PF21, PM14). Chỉ gọi từ nhóm /api/rental/admin.
/// Luôn khoá khu trước, người dùng sau. Nhật ký ghi ở khu của người đó, không ghi tên khu khác.
/// </summary>
public sealed class PropertyManagerAdministrationService(
    IUnitOfWork unitOfWork,
    IUserAccounts accounts,
    IPropertyRepository properties,
    IPropertyManagerRepository managers,
    IPropertyManagerQueries queries,
    IRentalAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public Task<IReadOnlyList<PropertyManagerSummary>> ListAsync(CancellationToken cancellationToken) => queries.ListAsync(cancellationToken);

    public Task<IReadOnlyList<AssignableOwner>> ListAssignableOwnersAsync(CancellationToken cancellationToken) =>
        queries.ListAssignableOwnersAsync(cancellationToken);

    /// <returns>Id của tài khoản mới.</returns>
    public Task<long> CreateAsync(CreatePropertyManagerRequest request, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await EnsurePropertyExistsAsync(request.PropertyId, transactionToken);
                var account = new NewUserAccount(
                    request.Username, request.LastName, request.FirstName, request.Password, UserRole.PropertyManager);
                var userId = await accounts.CreateAsync(account, transactionToken);
                managers.Add(PropertyManager.Create(userId, request.PropertyId, timeProvider.GetUtcNow()));

                var values = new { account.Username, account.LastName, account.FirstName };
                auditLogger.Log(request.PropertyId, RentalAudit.CreateUser, RentalAudit.UsersTable, userId, null, values);
                return userId;
            },
            cancellationToken);

    /// <summary>Sửa họ tên, khu được giao. Đổi khu thì người đó bị đăng xuất khỏi mọi máy (mục 17.2).</summary>
    public Task UpdateAsync(long userId, UpdatePropertyManagerRequest request, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await EnsurePropertyExistsAsync(request.PropertyId, transactionToken);
                var account = await LockManagerAccountAsync(userId, transactionToken);
                var manager = await managers.FindByUserAsync(userId, transactionToken);

                var newFullName = await accounts.RenameAsync(userId, request.LastName, request.FirstName, transactionToken);
                if (manager is null)
                {
                    // Khu cũ đã bị xoá (PF25)
                    Assign(request.PropertyId, account);
                }
                else if (manager.PropertyId != request.PropertyId)
                {
                    MoveTo(request.PropertyId, manager, account);
                    await accounts.EndAllOpenSessionsAsync(userId, transactionToken);
                }

                if (newFullName != account.FullName)
                {
                    var (oldValues, newValues) = (new { account.FullName }, new { FullName = newFullName });
                    auditLogger.Log(request.PropertyId, RentalAudit.UpdateUser, RentalAudit.UsersTable, userId, oldValues, newValues);
                }
            },
            cancellationToken);

    /// <summary>Người bị khoá bị đăng xuất ngay và không đăng nhập lại được.</summary>
    public Task LockAsync(long userId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var (account, manager) = await LockManagerAsync(userId, transactionToken);
                if (account.Status == UserStatus.Locked)
                {
                    return;
                }

                await accounts.LockAsync(userId, transactionToken);
                LogAboutAccount(manager.PropertyId, RentalAudit.LockUser, account);
            },
            cancellationToken);

    public Task UnlockAsync(long userId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var (account, manager) = await LockManagerAsync(userId, transactionToken);
                if (account.Status == UserStatus.Active)
                {
                    return;
                }

                await accounts.UnlockAsync(userId, transactionToken);
                LogAboutAccount(manager.PropertyId, RentalAudit.UnlockUser, account);
            },
            cancellationToken);

    public Task ResetPasswordAsync(long userId, string newPassword, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var (account, manager) = await LockManagerAsync(userId, transactionToken);
                await accounts.ResetPasswordAsync(userId, newPassword, transactionToken);

                // Không ghi mật khẩu hay mã băm vào nhật ký (mục 16.2), chỉ ghi là đã đổi
                LogAboutAccount(manager.PropertyId, RentalAudit.ResetPassword, account);
            },
            cancellationToken);

    /// <summary>
    /// Giao khu cho chủ tiệm, hoặc đổi khu đã giao. Không đăng xuất: máy đó có thể đang bán rửa xe,
    /// và quyền phòng trọ được tra lại ở mỗi yêu cầu.
    /// </summary>
    public Task AssignOwnerAsync(long userId, long propertyId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await EnsurePropertyExistsAsync(propertyId, transactionToken);

                // Khoá dòng người dùng: chủ tiệm không bị hạ thành thu ngân ở M20 trong lúc đang giao khu
                var account = await accounts.FindForUpdateAsync(userId, transactionToken);
                if (account?.Role != UserRole.Owner)
                {
                    throw RentalErrors.AccountNotAssignable();
                }

                var manager = await managers.FindByUserAsync(userId, transactionToken);
                if (manager is null)
                {
                    Assign(propertyId, account);
                }
                else if (manager.PropertyId != propertyId)
                {
                    MoveTo(propertyId, manager, account);
                }
            },
            cancellationToken);

    /// <summary>
    /// Bỏ giao khu của chủ tiệm: mất quyền phòng trọ từ yêu cầu kế tiếp, không đăng xuất. Người đã bị hạ thành thu ngân
    /// cũng bỏ giao được. Tài khoản quản lý khu thì chỉ khoá hoặc đổi khu.
    /// </summary>
    public Task UnassignOwnerAsync(long userId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var account = await accounts.FindForUpdateAsync(userId, transactionToken);
                if (account is null || account.Role == UserRole.PropertyManager)
                {
                    throw UserErrors.UserNotFound();
                }

                if (await managers.FindByUserAsync(userId, transactionToken) is { } manager)
                {
                    managers.Remove(manager);
                    LogAboutAccount(manager.PropertyId, RentalAudit.UnassignProperty, account);
                }
            },
            cancellationToken);

    private void Assign(long propertyId, UserAccount account)
    {
        managers.Add(PropertyManager.Create(account.Id, propertyId, timeProvider.GetUtcNow()));
        LogAboutAccount(propertyId, RentalAudit.AssignProperty, account);
    }

    private void MoveTo(long propertyId, PropertyManager manager, UserAccount account)
    {
        LogAboutAccount(manager.PropertyId, RentalAudit.UnassignProperty, account);
        manager.MoveTo(propertyId, timeProvider.GetUtcNow());
        LogAboutAccount(propertyId, RentalAudit.AssignProperty, account);
    }

    private void LogAboutAccount(long propertyId, string action, UserAccount account) =>
        auditLogger.Log(propertyId, action, RentalAudit.UsersTable, account.Id, null, new { account.Username, account.FullName });

    private async Task<(UserAccount Account, PropertyManager Manager)> LockManagerAsync(long userId, CancellationToken cancellationToken)
    {
        var account = await LockManagerAccountAsync(userId, cancellationToken);
        var manager = await managers.FindByUserAsync(userId, cancellationToken) ?? throw UserErrors.UserNotFound();
        return (account, manager);
    }

    // Chỉ tài khoản quản lý khu: mật khẩu, khoá tài khoản của chủ tiệm làm ở trang rửa xe (M20)
    private async Task<UserAccount> LockManagerAccountAsync(long userId, CancellationToken cancellationToken)
    {
        var account = await accounts.FindForUpdateAsync(userId, cancellationToken);
        return account?.Role == UserRole.PropertyManager ? account : throw UserErrors.UserNotFound();
    }

    private async Task EnsurePropertyExistsAsync(long propertyId, CancellationToken cancellationToken)
    {
        if (await properties.FindForUpdateAsync(propertyId, cancellationToken) is null)
        {
            throw RentalErrors.PropertyNotFound();
        }
    }
}
