using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using Rental.Application.Abstractions;
using Rental.Application.Properties;
using Rental.Application.Records;
using Rental.Domain.Billing;
using Rental.Domain.Cashbook;
using Rental.Domain.Common;
using Rental.Domain.Properties;

namespace Rental.Application.Administration;

/// <summary>Thêm, xoá khu, bật tắt bảo trì (PM14). Chỉ gọi từ nhóm /api/rental/admin, đã chặn người không phải cấp cao nhất.</summary>
public sealed class PropertyAdministrationService(
    IUnitOfWork unitOfWork,
    IPropertyRepository properties,
    IPropertyQueries queries,
    ICurrentUser currentUser,
    IRentalAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    private const int MaxReasonLength = 200;
    private const string ExpiredReason = "Tự xoá sau 30 ngày trong Thùng rác";

    public Task<IReadOnlyList<PropertySummary>> ListAsync(CancellationToken cancellationToken) =>
        queries.ListSummariesAsync(cancellationToken);

    /// <summary>Khu và quỹ tiền mặt của khu cùng lưu hoặc cùng không lưu (R-Q2). Mã ngắn trùng thì chỉ mục chặn.</summary>
    /// <returns>Id của khu mới.</returns>
    public Task<long> CreateAsync(string? code, PropertySettingsInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var now = timeProvider.GetUtcNow();
                var property = Property.Create(code ?? "", input.ToSettings(), now);
                properties.Add(property);

                // Lưu để có id cho quỹ và nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                properties.Add(Fund.CreateCash(property.Id, VietnamClock.DateOf(now), now));
                auditLogger.Log(
                    property.Id, RentalAudit.CreateProperty, RentalAudit.PropertiesTable, property.Id, null, PropertyView.Of(property));
                return property.Id;
            },
            cancellationToken);

    /// <param name="reason">Không bắt buộc, chỉ ghi vào nhật ký.</param>
    public Task StartMaintenanceAsync(long propertyId, string? reason, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var checkedReason = NameRules.OptionalName(reason, MaxReasonLength, "Lý do");
                var property = await GetForUpdateAsync(propertyId, transactionToken);
                if (property.IsUnderMaintenance)
                {
                    return;
                }

                property.StartMaintenance(timeProvider.GetUtcNow());
                var values = checkedReason is null ? null : new { reason = checkedReason };
                auditLogger.Log(propertyId, RentalAudit.StartMaintenance, RentalAudit.PropertiesTable, propertyId, null, values);
            },
            cancellationToken);

    public Task EndMaintenanceAsync(long propertyId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var property = await GetForUpdateAsync(propertyId, transactionToken);
                if (!property.IsUnderMaintenance)
                {
                    return;
                }

                property.EndMaintenance(timeProvider.GetUtcNow());
                auditLogger.Log(propertyId, RentalAudit.EndMaintenance, RentalAudit.PropertiesTable, propertyId, null, null);
            },
            cancellationToken);

    /// <summary>Nhà trọ và phòng khôi phục được.</summary>
    public Task<RentalTrash> ListTrashAsync(CancellationToken cancellationToken) => queries.ListTrashAsync(timeProvider.GetUtcNow() - Bill.TrashRetention, cancellationToken);

    /// <summary>Chuyển khu vào Thùng rác, kể cả khi còn người thuê, nợ, cọc, tiền trong quỹ; không đổi số liệu nào (PF25).</summary>
    /// <param name="confirmedCode">Mã khu người dùng gõ lại.</param>
    public Task MoveToTrashAsync(long propertyId, string? confirmedCode, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var property = await GetForUpdateAsync(propertyId, transactionToken);
                EnsureCodeConfirmed(property, confirmedCode);

                var userId = currentUser.UserId ?? throw new InvalidOperationException("Chỉ xoá nhà trọ từ app khi đã đăng nhập.");
                property.MoveToTrash(userId, timeProvider.GetUtcNow());
                auditLogger.Log(
                    propertyId, RentalAudit.TrashProperty, RentalAudit.PropertiesTable, propertyId, new { property.Code, property.Name }, null);
            },
            cancellationToken);

    public Task RestoreAsync(long propertyId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var property = await GetInTrashForUpdateAsync(propertyId, transactionToken);
                property.Restore(timeProvider.GetUtcNow());
                auditLogger.Log(
                    propertyId, RentalAudit.RestoreProperty, RentalAudit.PropertiesTable, propertyId, null, new { property.Code, property.Name });
            },
            cancellationToken);

    /// <summary>Xoá hẳn khu trong Thùng rác cùng mọi số liệu của khu, không khôi phục được. Nhật ký vẫn giữ.</summary>
    /// <param name="confirmedCode">Mã khu người dùng gõ lại.</param>
    public Task DeletePermanentlyAsync(long propertyId, string? confirmedCode, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var property = await GetInTrashForUpdateAsync(propertyId, transactionToken);
                EnsureCodeConfirmed(property, confirmedCode);

                await properties.DeleteWithAllDataAsync(propertyId, timeProvider.GetUtcNow(), transactionToken);
                auditLogger.Log(
                    propertyId, RentalAudit.DeleteProperty, RentalAudit.PropertiesTable, propertyId, new { property.Code, property.Name }, null);
            },
            cancellationToken);

    /// <summary>Xoá hẳn khu đã ở Thùng rác đủ 30 ngày. Nhật ký ghi tên người đã bấm xoá.</summary>
    public async Task DeleteExpiredTrashAsync(CancellationToken cancellationToken)
    {
        var latestDeletedAt = timeProvider.GetUtcNow() - Property.TrashRetention;
        foreach (var propertyId in await properties.ListIdsInTrashSinceAsync(latestDeletedAt, cancellationToken))
        {
            await unitOfWork.RunInTransactionAsync(
                async transactionToken =>
                {
                    // Xem lại sau khi khoá: có thể vừa được khôi phục
                    var property = await properties.FindInTrashForUpdateAsync(propertyId, transactionToken);
                    if (property is not { DeletedById: { } deletedById } || property.DeletedAt > latestDeletedAt)
                    {
                        return;
                    }

                    await properties.DeleteWithAllDataAsync(propertyId, timeProvider.GetUtcNow(), transactionToken);
                    auditLogger.LogOnBehalfOf(
                        deletedById,
                        propertyId,
                        RentalAudit.DeleteProperty,
                        RentalAudit.PropertiesTable,
                        propertyId,
                        new { property.Code, property.Name },
                        new { reason = ExpiredReason });
                },
                cancellationToken);
        }
    }

    private static void EnsureCodeConfirmed(Property property, string? confirmedCode)
    {
        if (!string.Equals(confirmedCode?.Trim(), property.Code, StringComparison.OrdinalIgnoreCase))
        {
            throw RentalErrors.PropertyCodeMismatch();
        }
    }

    private async Task<Property> GetInTrashForUpdateAsync(long propertyId, CancellationToken cancellationToken) =>
        await properties.FindInTrashForUpdateAsync(propertyId, cancellationToken) ?? throw RentalErrors.PropertyNotFound();

    private async Task<Property> GetForUpdateAsync(long propertyId, CancellationToken cancellationToken) =>
        await properties.FindForUpdateAsync(propertyId, cancellationToken) ?? throw RentalErrors.PropertyNotFound();
}

/// <summary>Một dòng danh sách khu (PM14).</summary>
public sealed record PropertySummary(
    long Id,
    string Code,
    string Name,
    string? Address,
    int RoomCount,
    int OccupiedRoomCount,
    IReadOnlyList<string> ManagerNames,
    DateTimeOffset? UnderMaintenanceSince);

/// <summary>Thùng rác (PM14).</summary>
/// <param name="Rooms">Phòng đã xoá mềm của các khu đang dùng; không tự mất (PF24).</param>
/// <param name="Bills">Hoá đơn đã xoá của các khu đang dùng, còn trong hạn khôi phục (PF26).</param>
public sealed record RentalTrash(
    IReadOnlyList<DeletedProperty> Properties, IReadOnlyList<DeletedRoom> Rooms, IReadOnlyList<DeletedBill> Bills);

/// <param name="PermanentlyDeletedAt">Lúc app sẽ tự xoá hẳn.</param>
public sealed record DeletedProperty(
    long Id, string Code, string Name, DateTimeOffset DeletedAt, string DeletedByName, DateTimeOffset PermanentlyDeletedAt);

/// <param name="Period">Tháng, dạng 2026-12.</param>
/// <param name="RestorableUntil">Sau lúc này không khôi phục được nữa.</param>
public sealed record DeletedBill(
    long Id,
    string Code,
    string RoomCode,
    string Period,
    long TotalAmount,
    long PropertyId,
    string PropertyName,
    DateTimeOffset DeletedAt,
    string DeletedByName,
    DateTimeOffset RestorableUntil);

public sealed record DeletedRoom(long Id, string Code, long PropertyId, string PropertyName, DateTimeOffset DeletedAt);
