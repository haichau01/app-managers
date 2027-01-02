using AppManagers.Shared.Records;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Rental.Application.Properties;
using Rental.Application.Records;

namespace Rental.Api.Properties;

/// <summary>
/// Dữ liệu của một khu: cài đặt, phòng, phí dịch vụ, nhật ký (PM02, PM04, PM05, PM15). Mỗi use case tự kiểm tra khu qua RentalAccess:
/// khu của người khác trả 404, khu đang bảo trì từ chối ghi. Thêm endpoint thì RentalAccessEndpointsTests tự thử cả hai.
/// </summary>
internal static class PropertyEndpoints
{
    public static IEndpointRouteBuilder MapPropertyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var property = endpoints.MapGroup("/properties/{propertyId:long}");

        property.MapGet("", GetSettingsAsync);
        property.MapPut("", UpdateSettingsAsync);

        property.MapGet("/rooms", ListRoomsAsync);
        property.MapPost("/rooms", CreateRoomAsync);
        property.MapGet("/rooms/{roomId:long}", GetRoomAsync);
        property.MapPut("/rooms/{roomId:long}", UpdateRoomAsync);
        property.MapDelete("/rooms/{roomId:long}", DeleteRoomAsync);

        // Phòng đã từng cho thuê: chỉ cấp cao nhất và quản trị xoá mềm (bảng 17.2)
        property.MapPost("/rooms/{roomId:long}/soft-delete", SoftDeleteRoomAsync).RequireAuthorization(RentalModule.RentalAdministratorsPolicy);
        property.MapPost("/rooms/{roomId:long}/restore", RestoreRoomAsync).RequireAuthorization(RentalModule.RentalAdministratorsPolicy);

        property.MapGet("/service-fees", ListServiceFeesAsync);
        property.MapPost("/service-fees", CreateServiceFeeAsync);
        property.MapPut("/service-fees/{serviceFeeId:long}", UpdateServiceFeeAsync);

        // Nhật ký chỉ cấp cao nhất xem, kể cả nhật ký của khu mình quản lý (bảng 17.2, sửa ở 1.46)
        property.MapGet("/audit-logs", ListAuditLogsAsync).RequireAuthorization(RentalModule.RentalAdministratorsPolicy);

        return endpoints;
    }

    private static Task<PropertyView> GetSettingsAsync(long propertyId, PropertySettingsService service, CancellationToken cancellationToken) =>
        service.GetAsync(propertyId, cancellationToken);

    private static async Task<IResult> UpdateSettingsAsync(
        long propertyId, PropertySettingsInput body, PropertySettingsService service, CancellationToken cancellationToken)
    {
        await service.UpdateAsync(propertyId, body, cancellationToken);
        return Results.NoContent();
    }

    private static Task<IReadOnlyList<RoomListItem>> ListRoomsAsync(long propertyId, RoomService service, CancellationToken cancellationToken) =>
        service.ListAsync(propertyId, cancellationToken);

    private static Task<RoomDetail> GetRoomAsync(long propertyId, long roomId, RoomService service, CancellationToken cancellationToken) =>
        service.GetAsync(propertyId, roomId, cancellationToken);

    private static async Task<IResult> CreateRoomAsync(long propertyId, RoomInput body, RoomService service, CancellationToken cancellationToken)
    {
        var roomId = await service.CreateAsync(propertyId, body, cancellationToken);
        return Results.Created($"/api/rental/properties/{propertyId}/rooms/{roomId}", new CreatedResponse(roomId));
    }

    private static async Task<IResult> UpdateRoomAsync(
        long propertyId, long roomId, RoomInput body, RoomService service, CancellationToken cancellationToken)
    {
        await service.UpdateAsync(propertyId, roomId, body, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteRoomAsync(long propertyId, long roomId, RoomService service, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(propertyId, roomId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> SoftDeleteRoomAsync(long propertyId, long roomId, RoomService service, CancellationToken cancellationToken)
    {
        await service.SoftDeleteAsync(propertyId, roomId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> RestoreRoomAsync(long propertyId, long roomId, RoomService service, CancellationToken cancellationToken)
    {
        await service.RestoreAsync(propertyId, roomId, cancellationToken);
        return Results.NoContent();
    }

    private static Task<IReadOnlyList<ServiceFeeView>> ListServiceFeesAsync(
        long propertyId, ServiceFeeService service, CancellationToken cancellationToken) =>
        service.ListAsync(propertyId, cancellationToken);

    private static async Task<IResult> CreateServiceFeeAsync(
        long propertyId, ServiceFeeInput body, ServiceFeeService service, CancellationToken cancellationToken)
    {
        var serviceFeeId = await service.CreateAsync(propertyId, body, cancellationToken);
        return Results.Created($"/api/rental/properties/{propertyId}/service-fees/{serviceFeeId}", new CreatedResponse(serviceFeeId));
    }

    private static async Task<IResult> UpdateServiceFeeAsync(
        long propertyId, long serviceFeeId, UpdateServiceFeeBody body, ServiceFeeService service, CancellationToken cancellationToken)
    {
        // Thiếu isActive thì giữ là đang dùng: không lỡ ngừng một phí vì app gửi thiếu trường
        await service.UpdateAsync(
            propertyId, serviceFeeId, new ServiceFeeInput(body.Name, body.Basis, body.UnitPrice), body.IsActive ?? true, cancellationToken);
        return Results.NoContent();
    }

    /// <param name="from">Ngày bắt đầu, dạng 2026-12-05, theo giờ Việt Nam.</param>
    /// <param name="to">Ngày kết thúc, gồm trọn ngày đó.</param>
    /// <param name="action">Các việc có tên khớp chữ cần tìm (xem AuditLogSearch).</param>
    /// <param name="before">Id nhỏ nhất của trang trước (nextBefore), để lấy trang sau.</param>
    private static async Task<RentalAuditLogPageResponse> ListAuditLogsAsync(
        long propertyId,
        DateOnly? from,
        DateOnly? to,
        long? userId,
        string? search,
        string[] action,
        long? before,
        RentalAuditLogService service,
        CancellationToken cancellationToken) =>
        RentalAuditLogPageResponse.Of(
            await service.ListOfPropertyAsync(propertyId, new AuditLogFilter(from, to, userId, before, AuditLogSearch.Of(search, action)), cancellationToken));

    internal sealed record UpdateServiceFeeBody(string? Name, string? Basis, long? UnitPrice, bool? IsActive);
}
