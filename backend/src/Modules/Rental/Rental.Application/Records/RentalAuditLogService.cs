using AppManagers.Shared.Records;
using Rental.Application.Abstractions;
using Rental.Application.Access;

namespace Rental.Application.Records;

/// <summary>Xem nhật ký phòng trọ: của một khu (PM15) hoặc mọi khu (PM14). Chỉ cấp cao nhất, chặn ở endpoint (bảng 17.2).</summary>
public sealed class RentalAuditLogService(IRentalAuditLogQueries queries, RentalAccess access)
{
    public async Task<RentalAuditLogPage> ListOfPropertyAsync(long propertyId, AuditLogFilter filter, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        return await ListAsync(propertyId, filter, cancellationToken);
    }

    /// <summary>Chỉ gọi từ nhóm /api/rental/admin, đã chặn người không phải cấp cao nhất.</summary>
    /// <param name="propertyId">Null là mọi khu.</param>
    public async Task<RentalAuditLogPage> ListAsync(long? propertyId, AuditLogFilter filter, CancellationToken cancellationToken)
    {
        var (fromInclusive, toExclusive) = AuditLogService.TimeRangeOf(filter);

        // Lấy thêm một dòng để biết còn trang sau mà không phải đếm
        var rows = await queries.ListAsync(
            new RentalAuditLogQuery(propertyId, fromInclusive, toExclusive, filter.UserId, filter.Search, filter.BeforeId, AuditLogService.PageSize + 1),
            cancellationToken);
        var items = rows.Take(AuditLogService.PageSize).ToList();

        return new RentalAuditLogPage(items, rows.Count > items.Count ? items[^1].Id : null);
    }
}

public sealed record RentalAuditLogQuery(
    long? PropertyId, DateTimeOffset? FromInclusive, DateTimeOffset? ToExclusive, long? UserId, AuditLogSearch? Search, long? BeforeId, int Take);

/// <summary>Một dòng nhật ký. Trước, sau là JSON đã ghi.</summary>
public sealed record RentalAuditLogEntry(
    long Id,
    DateTimeOffset CreatedAt,
    string PropertyName,
    string UserFullName,
    string Action,
    string EntityType,
    long EntityId,
    string? OldValues,
    string? NewValues);

/// <param name="NextBeforeId">Id để lấy trang sau; null khi đã hết.</param>
public sealed record RentalAuditLogPage(IReadOnlyList<RentalAuditLogEntry> Items, long? NextBeforeId);
