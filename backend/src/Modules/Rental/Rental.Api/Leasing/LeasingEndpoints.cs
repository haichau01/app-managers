using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Rental.Application.Billing;
using Rental.Application.Cashbook;
using Rental.Application.Leasing;

namespace Rental.Api.Leasing;

/// <summary>Khách thuê, ảnh CCCD, hợp đồng, nhận cọc, trả phòng (PF08–PF11; PM06, PM07, PM11). Quyền theo khu do use case kiểm tra.</summary>
internal static class LeasingEndpoints
{
    // Hơn mức 2 MB của ảnh một chút, để ảnh hơi quá cỡ nhận được câu báo rõ; lớn hơn nữa thì Kestrel cắt ngay
    private const long MaxUploadBytes = 4 * 1024 * 1024;

    public static IEndpointRouteBuilder MapLeasingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var property = endpoints.MapGroup("/properties/{propertyId:long}");

        property.MapGet("/tenants", ListTenantsAsync);
        property.MapPost("/tenants", CreateTenantAsync);
        property.MapGet("/tenants/{tenantId:long}", GetTenantAsync);
        property.MapPut("/tenants/{tenantId:long}", UpdateTenantAsync);
        property.MapGet("/tenants/{tenantId:long}/documents/{side}", GetDocumentAsync);
        property.MapPut("/tenants/{tenantId:long}/documents/{side}", SaveDocumentAsync)
            .WithMetadata(new RequestSizeLimitAttribute(MaxUploadBytes));

        property.MapPost("/rooms/{roomId:long}/leases", CreateLeaseAsync);
        property.MapPut("/leases/{leaseId:long}", UpdateLeaseAsync);
        property.MapPost("/leases/{leaseId:long}/cancel", CancelLeaseAsync);
        property.MapPost("/leases/{leaseId:long}/deposits", ReceiveDepositAsync);
        property.MapPost("/leases/{leaseId:long}/move-out/preview", PreviewMoveOutAsync);
        property.MapPost("/leases/{leaseId:long}/move-out", MoveOutAsync);
        property.MapPost("/leases/{leaseId:long}/move-out/cancel", CancelMoveOutAsync);
        property.MapDelete("/leases/{leaseId:long}/occupants/{tenantId:long}", RemoveOccupantAsync);

        return endpoints;
    }

    /// <summary>Phần chỉ cấp cao nhất làm được (mục 17.2); nhóm đã kiểm tra vai trò.</summary>
    public static IEndpointRouteBuilder MapLeasingAdministrationEndpoints(this IEndpointRouteBuilder administration)
    {
        administration.MapDelete("/properties/{propertyId:long}/tenants/{tenantId:long}/documents", DeleteDocumentsAsync);
        return administration;
    }

    private static Task<IReadOnlyList<TenantSummary>> ListTenantsAsync(
        long propertyId, TenantService service, CancellationToken cancellationToken) =>
        service.ListAsync(propertyId, cancellationToken);

    private static Task<TenantDetail> GetTenantAsync(
        long propertyId, long tenantId, TenantService service, CancellationToken cancellationToken) =>
        service.GetAsync(propertyId, tenantId, cancellationToken);

    private static async Task<IResult> CreateTenantAsync(
        long propertyId, TenantInput body, TenantService service, CancellationToken cancellationToken)
    {
        var tenantId = await service.CreateAsync(propertyId, body, cancellationToken);
        return Results.Created($"/api/rental/properties/{propertyId}/tenants/{tenantId}", new CreatedResponse(tenantId));
    }

    private static async Task<IResult> UpdateTenantAsync(
        long propertyId, long tenantId, TenantInput body, TenantService service, CancellationToken cancellationToken)
    {
        await service.UpdateAsync(propertyId, tenantId, body, cancellationToken);
        return Results.NoContent();
    }

    /// <summary>Trình duyệt không lưu đệm: SecurityHeaders đặt no-store cho mọi API (mục 17.8).</summary>
    private static async Task<IResult> GetDocumentAsync(
        long propertyId, long tenantId, string side, TenantService service, CancellationToken cancellationToken)
    {
        var file = await service.GetDocumentAsync(propertyId, tenantId, side, cancellationToken);
        return Results.Bytes(file.Content, file.ContentType);
    }

    /// <summary>Thân yêu cầu là chính nội dung ảnh, không phải form nhiều phần.</summary>
    private static async Task<IResult> SaveDocumentAsync(
        long propertyId, long tenantId, string side, HttpRequest request, TenantService service, CancellationToken cancellationToken)
    {
        // Đọc trước khi vào use case: mạng chậm thì không giữ khoá khu trong lúc chờ ảnh
        using var content = new MemoryStream();
        await request.Body.CopyToAsync(content, cancellationToken);
        await service.SaveDocumentAsync(propertyId, tenantId, side, content.ToArray(), cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteDocumentsAsync(
        long propertyId, long tenantId, TenantService service, CancellationToken cancellationToken)
    {
        await service.DeleteDocumentsAsync(propertyId, tenantId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> CreateLeaseAsync(
        long propertyId, long roomId, NewLeaseInput body, LeaseService service, CancellationToken cancellationToken)
    {
        var leaseId = await service.CreateAsync(propertyId, roomId, body, cancellationToken);
        return Results.Created($"/api/rental/properties/{propertyId}/rooms/{roomId}", new CreatedResponse(leaseId));
    }

    private static async Task<IResult> UpdateLeaseAsync(
        long propertyId, long leaseId, LeaseInput body, LeaseService service, CancellationToken cancellationToken)
    {
        await service.UpdateAsync(propertyId, leaseId, body, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> CancelLeaseAsync(
        long propertyId, long leaseId, CancelBody body, LeaseService service, CancellationToken cancellationToken)
    {
        await service.CancelAsync(propertyId, leaseId, body.Reason, cancellationToken);
        return Results.NoContent();
    }

    private static Task<FundEntryReference> ReceiveDepositAsync(
        long propertyId, long leaseId, DepositInput body, LeaseService service, CancellationToken cancellationToken) =>
        service.ReceiveDepositAsync(propertyId, leaseId, body, cancellationToken);

    private static Task<MoveOutPreview> PreviewMoveOutAsync(
        long propertyId, long leaseId, MoveOutInput body, MoveOutService service, CancellationToken cancellationToken) =>
        service.PreviewAsync(propertyId, leaseId, body, cancellationToken);

    private static Task<BillReference> MoveOutAsync(
        long propertyId, long leaseId, NewMoveOutInput body, MoveOutService service, CancellationToken cancellationToken) =>
        service.MoveOutAsync(propertyId, leaseId, body, cancellationToken);

    private static async Task<IResult> CancelMoveOutAsync(
        long propertyId, long leaseId, CancelBody body, MoveOutService service, CancellationToken cancellationToken)
    {
        await service.CancelAsync(propertyId, leaseId, body.Reason, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> RemoveOccupantAsync(
        long propertyId, long leaseId, long tenantId, TenantService service, CancellationToken cancellationToken)
    {
        await service.RemoveOccupantAsync(propertyId, leaseId, tenantId, cancellationToken);
        return Results.NoContent();
    }

    internal sealed record CancelBody(string? Reason);
}
