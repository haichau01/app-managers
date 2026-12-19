using System.Text.Json;
using AppManagers.Shared.Auth;
using AppManagers.Shared.Records;

namespace AppManagers.Host.Records;

/// <summary>Xem nhật ký (F36, M20): chỉ cấp cao nhất, chỉ đọc (bảng 2.2, sửa ở 1.46).</summary>
internal static class AuditLogEndpoints
{
    public static IEndpointRouteBuilder MapAuditLogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/audit-logs", ListAsync).RequireAuthorization(AuthorizationPolicies.SuperAdmin);
        return endpoints;
    }

    /// <param name="from">Ngày bắt đầu, dạng 2026-12-05, theo giờ Việt Nam.</param>
    /// <param name="to">Ngày kết thúc, gồm trọn ngày đó.</param>
    /// <param name="search">Chữ cần tìm: việc, tên người, mã phiếu, số tiền.</param>
    /// <param name="action">Các việc có tên khớp chữ cần tìm (xem AuditLogSearch).</param>
    /// <param name="before">Id nhỏ nhất của trang trước (nextBefore), để lấy trang sau.</param>
    private static async Task<AuditLogPageResponse> ListAsync(
        DateOnly? from,
        DateOnly? to,
        long? userId,
        string? search,
        string[] action,
        long? before,
        AuditLogService service,
        CancellationToken cancellationToken)
    {
        var page = await service.ListAsync(new AuditLogFilter(from, to, userId, before, AuditLogSearch.Of(search, action)), cancellationToken);
        return new AuditLogPageResponse(page.Items.Select(ToResponse).ToList(), page.NextBeforeId);
    }

    private static AuditLogEntryResponse ToResponse(AuditLogEntry entry) => new(
        entry.Id,
        entry.CreatedAt,
        entry.ActorType,
        entry.UserFullName,
        entry.Action,
        entry.EntityType,
        entry.EntityId,
        ParseJson(entry.OldValues),
        ParseJson(entry.NewValues));

    // Trước, sau đã là JSON trong cơ sở dữ liệu: gửi thành đối tượng để React đọc từng trường, không phải chuỗi lồng chuỗi
    private static JsonElement? ParseJson(string? json)
    {
        if (json is null)
        {
            return null;
        }

        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    internal sealed record AuditLogEntryResponse(
        long Id,
        DateTimeOffset CreatedAt,
        ActorType ActorType,
        string? UserFullName,
        string Action,
        string EntityType,
        long EntityId,
        JsonElement? OldValues,
        JsonElement? NewValues);

    internal sealed record AuditLogPageResponse(IReadOnlyList<AuditLogEntryResponse> Items, long? NextBefore);
}
