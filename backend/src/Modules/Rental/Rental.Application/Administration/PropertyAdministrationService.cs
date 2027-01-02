using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using Rental.Application.Abstractions;
using Rental.Application.Properties;
using Rental.Application.Records;
using Rental.Domain.Cashbook;
using Rental.Domain.Common;
using Rental.Domain.Properties;

namespace Rental.Application.Administration;

/// <summary>Thêm, xoá khu, bật tắt bảo trì (PM14). Chỉ gọi từ nhóm /api/rental/admin, đã chặn người không phải cấp cao nhất.</summary>
public sealed class PropertyAdministrationService(
    IUnitOfWork unitOfWork,
    IPropertyRepository properties,
    IPropertyQueries queries,
    IRentalAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    private const int MaxReasonLength = 200;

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

    /// <summary>
    /// Xoá hẳn khu cùng mọi số liệu của khu, kể cả khi còn người thuê, nợ, cọc, tiền trong quỹ; không khôi phục được (PF25).
    /// Nhật ký vẫn giữ.
    /// </summary>
    /// <param name="confirmedCode">Mã khu người dùng gõ lại.</param>
    public Task DeleteAsync(long propertyId, string? confirmedCode, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Mọi việc ghi của khu đều khoá khu trước, nên không có dữ liệu nào chen vào trong lúc xoá
                var property = await GetForUpdateAsync(propertyId, transactionToken);
                if (!string.Equals(confirmedCode?.Trim(), property.Code, StringComparison.OrdinalIgnoreCase))
                {
                    throw RentalErrors.PropertyCodeMismatch();
                }

                await properties.DeleteWithAllDataAsync(propertyId, timeProvider.GetUtcNow(), transactionToken);
                auditLogger.Log(
                    propertyId, RentalAudit.DeleteProperty, RentalAudit.PropertiesTable, propertyId, new { property.Code, property.Name }, null);
            },
            cancellationToken);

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
