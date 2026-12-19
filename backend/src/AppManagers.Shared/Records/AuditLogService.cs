using AppManagers.Shared.Common;

namespace AppManagers.Shared.Records;

/// <summary>Màn xem nhật ký ở M20 (F36, T31): mới nhất trước, mỗi lần một trang, lọc theo khoảng ngày, người và chữ cần tìm.</summary>
public sealed class AuditLogService(IAuditLogQueries queries)
{
    public const int PageSize = 50;
    public const string InvalidDateRangeCode = "INVALID_DATE_RANGE";

    public async Task<AuditLogPage> ListAsync(AuditLogFilter filter, CancellationToken cancellationToken)
    {
        var (fromInclusive, toExclusive) = TimeRangeOf(filter);

        // Lấy thêm một dòng để biết còn trang sau mà không phải đếm
        var rows = await queries.ListAsync(fromInclusive, toExclusive, filter.UserId, filter.Search, filter.BeforeId, PageSize + 1, cancellationToken);
        var hasMore = rows.Count > PageSize;
        var items = hasMore ? rows.Take(PageSize).ToList() : rows;

        return new AuditLogPage(items, hasMore ? items[^1].Id : null);
    }

    /// <summary>Khoảng ngày của bộ lọc đổi sang giờ; dùng chung cho nhật ký của mọi module.</summary>
    public static (DateTimeOffset? FromInclusive, DateTimeOffset? ToExclusive) TimeRangeOf(AuditLogFilter filter)
    {
        if (filter.FromDate > filter.ToDate)
        {
            throw new BusinessRuleException(BusinessRuleKind.Invalid, InvalidDateRangeCode, "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
        }

        // Ngày chia theo giờ Việt Nam (mục 16.2); "đến ngày" gồm trọn ngày đó.
        // Hai ngày ở biên lịch coi như không giới hạn: đầu ngày 01/01/0001 giờ Việt Nam rơi trước năm 1 theo UTC,
        // còn sau 31/12/9999 không còn ngày nào, nên đổi sang giờ sẽ lỗi
        var fromInclusive = filter.FromDate is { } fromDate && fromDate > DateOnly.MinValue
            ? VietnamClock.StartOf(fromDate)
            : (DateTimeOffset?)null;
        var toExclusive = filter.ToDate is { } toDate && toDate < DateOnly.MaxValue
            ? VietnamClock.StartOf(toDate.AddDays(1))
            : (DateTimeOffset?)null;

        return (fromInclusive, toExclusive);
    }
}
