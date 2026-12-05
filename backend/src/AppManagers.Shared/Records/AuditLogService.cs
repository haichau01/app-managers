using AppManagers.Shared.Common;

namespace AppManagers.Shared.Records;

/// <summary>Màn xem nhật ký ở M20 (F36, T31): mới nhất trước, mỗi lần một trang, lọc theo khoảng ngày và người.</summary>
public sealed class AuditLogService(IAuditLogQueries queries)
{
    public const int PageSize = 50;
    public const string InvalidDateRangeCode = "INVALID_DATE_RANGE";

    public async Task<AuditLogPage> ListAsync(AuditLogFilter filter, CancellationToken cancellationToken)
    {
        if (filter.FromDate > filter.ToDate)
        {
            throw new BusinessRuleException(BusinessRuleKind.Invalid, InvalidDateRangeCode, "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
        }

        // Ngày chia theo giờ Việt Nam (mục 16.2); "đến ngày" gồm trọn ngày đó
        var fromInclusive = filter.FromDate is { } fromDate ? VietnamClock.StartOf(fromDate) : (DateTimeOffset?)null;
        var toExclusive = filter.ToDate is { } toDate ? VietnamClock.StartOf(toDate.AddDays(1)) : (DateTimeOffset?)null;

        // Lấy thêm một dòng để biết còn trang sau mà không phải đếm
        var rows = await queries.ListAsync(fromInclusive, toExclusive, filter.UserId, filter.BeforeId, PageSize + 1, cancellationToken);
        var hasMore = rows.Count > PageSize;
        var items = hasMore ? rows.Take(PageSize).ToList() : rows;

        return new AuditLogPage(items, hasMore ? items[^1].Id : null);
    }
}
