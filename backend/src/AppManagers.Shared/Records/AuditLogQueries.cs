namespace AppManagers.Shared.Records;

/// <summary>Đọc nhật ký cho M20; chỉ đọc (mục 9.3: nhật ký chỉ thêm, không sửa, không xoá).</summary>
public interface IAuditLogQueries
{
    /// <summary>
    /// Mới nhất trước (id giảm dần), kèm họ tên người làm. Chỉ phần rửa xe và tài khoản của tiệm (bảng 2.2, 1.33):
    /// không có việc quản lý khu làm, không có dòng về tài khoản cấp cao nhất, quản lý khu.
    /// </summary>
    /// <param name="fromInclusive">Từ lúc này trở đi; null là không giới hạn.</param>
    /// <param name="toExclusive">Trước lúc này; null là không giới hạn.</param>
    /// <param name="search">Null là không tìm theo chữ.</param>
    /// <param name="beforeId">Chỉ lấy dòng có id nhỏ hơn, để "Xem thêm" không trùng, không sót khi có dòng mới.</param>
    Task<IReadOnlyList<AuditLogEntry>> ListAsync(
        DateTimeOffset? fromInclusive,
        DateTimeOffset? toExclusive,
        long? userId,
        AuditLogSearch? search,
        long? beforeId,
        int take,
        CancellationToken cancellationToken);

    /// <summary>Có dòng nhật ký với việc này ghi sau lúc đã cho hay không.</summary>
    Task<bool> ExistsAfterAsync(string action, DateTimeOffset after, CancellationToken cancellationToken);

    /// <summary>Có dòng nào của một trong các việc này mà giá trị sau khi đổi chứa đúng trường và giá trị đó không.</summary>
    Task<bool> ExistsWithNewValueAsync(IReadOnlyList<string> actions, string field, string value, CancellationToken cancellationToken);

    /// <summary>Lần gần nhất có người làm việc này; null khi chưa có lần nào.</summary>
    Task<LatestAuditLog?> FindLatestAsync(string action, CancellationToken cancellationToken);
}

/// <summary>Một dòng nhật ký. Trước, sau là JSON đã ghi, không có mật khẩu.</summary>
public sealed record AuditLogEntry(
    long Id,
    DateTimeOffset CreatedAt,
    ActorType ActorType,
    long? UserId,
    string? UserFullName,
    string Action,
    string EntityType,
    long EntityId,
    string? OldValues,
    string? NewValues);

/// <summary>Lần gần nhất của một việc: lúc nào, ai làm.</summary>
public sealed record LatestAuditLog(DateTimeOffset CreatedAt, string? UserFullName);

/// <summary>Lọc theo ngày giờ Việt Nam, người (T31) và chữ cần tìm.</summary>
public sealed record AuditLogFilter(DateOnly? FromDate, DateOnly? ToDate, long? UserId, long? BeforeId, AuditLogSearch? Search = null);

/// <param name="NextBeforeId">Đưa vào <see cref="AuditLogFilter.BeforeId"/> để lấy trang sau; null khi đã hết.</param>
public sealed record AuditLogPage(IReadOnlyList<AuditLogEntry> Items, long? NextBeforeId);
