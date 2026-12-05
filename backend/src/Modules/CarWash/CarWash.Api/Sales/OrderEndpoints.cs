using System.Security.Claims;
using CarWash.Application.Catalog;
using CarWash.Application.Sales;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Sales;

/// <summary>
/// Đơn hàng: lưu tạm, xem, huỷ đơn lưu tạm (F14, F23, F24). Cả hai vai trò; quyền theo ngày của thu ngân ở Application
/// (bảng 2.2). Không trả giá vốn cho ai (mục 6 thiết kế source base).
/// </summary>
internal static class OrderEndpoints
{
    // Đơn của tiệm rửa xe ít dòng; giới hạn để một yêu cầu lạ không làm máy chủ tính quá lâu
    private const int MaxLines = 200;

    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var orders = endpoints.MapGroup("/orders");

        orders.MapPost("/drafts", SaveDraftAsync);
        orders.MapGet("/{orderId:long}", GetAsync);
        orders.MapPost("/{orderId:long}/cancel-draft", CancelDraftAsync);

        return endpoints;
    }

    private static async Task<IResult> SaveDraftAsync(
        SaveDraftBody body,
        ClaimsPrincipal user,
        SaveDraftHandler handler,
        OrderViewService view,
        CancellationToken cancellationToken)
    {
        if (Validate(body) is { } invalid)
        {
            return invalid;
        }

        var actor = SalesActors.From(user);
        var orderId = await handler.HandleAsync(body.ToCommand(), actor, cancellationToken);
        return Results.Ok(await view.GetAsync(orderId, actor, cancellationToken));
    }

    private static Task<OrderDetail> GetAsync(long orderId, ClaimsPrincipal user, OrderViewService view, CancellationToken cancellationToken) =>
        view.GetAsync(orderId, SalesActors.From(user), cancellationToken);

    private static async Task<IResult> CancelDraftAsync(
        long orderId,
        CancelDraftBody? body,
        ClaimsPrincipal user,
        CancelDraftHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(orderId, body?.Reason, SalesActors.From(user), cancellationToken);
        return Results.NoContent();
    }

    // Kiểm tra hình thức: thiếu trường, kiểu lạ là lỗi phía app (mục 1 thiết kế source base, "Kiểm tra dữ liệu")
    private static IResult? Validate(SaveDraftBody body)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(body.ClientOrderId))
        {
            errors["clientOrderId"] = ["Thiếu mã chống trùng của đơn."];
        }

        if (body.OrderDiscountType is { } orderDiscountType && !DiscountTypes.IsKnown(orderDiscountType))
        {
            errors["orderDiscountType"] = ["Kiểu giảm cả đơn là AMOUNT hoặc PERCENT."];
        }

        if (body.Lines is null || body.Lines.Count > MaxLines)
        {
            errors["lines"] = [$"Đơn có từ 1 đến {MaxLines} dòng."];
        }

        foreach (var (line, index) in (body.Lines ?? []).Select((line, index) => (line, index)))
        {
            if (line.ProductId is null || line.Quantity is null || line.UnitPrice is null)
            {
                errors[$"lines[{index}]"] = ["Dòng thiếu sản phẩm, số lượng hoặc đơn giá."];
            }
            else if (line.DiscountType is { } discountType && !LineDiscountTypes.IsKnown(discountType))
            {
                errors[$"lines[{index}].discountType"] = ["Kiểu giảm là AMOUNT, PERCENT hoặc NEW_PRICE."];
            }
        }

        return errors.Count == 0 ? null : Results.ValidationProblem(errors);
    }

    internal sealed record SaveDraftLineBody(
        long? LineId,
        long? ProductId,
        decimal? Quantity,
        long? UnitPrice,
        string? DiscountType,
        long? DiscountAmount,
        decimal? DiscountPercent,
        long? NewPrice,
        string? Note);

    internal sealed record SaveDraftBody(
        string? ClientOrderId,
        int? Version,
        string? LicensePlate,
        string? CustomerName,
        string? CustomerPhone,
        string? OrderDiscountType,
        long? OrderDiscountAmount,
        decimal? OrderDiscountPercent,
        IReadOnlyList<SaveDraftLineBody>? Lines)
    {
        // Chỉ gọi sau Validate
        public SaveDraftCommand ToCommand() => new(
            ClientOrderId!.Trim(),
            Version,
            LicensePlate,
            CustomerName,
            CustomerPhone,
            OrderDiscountType,
            OrderDiscountAmount,
            OrderDiscountPercent,
            [.. Lines!.Select(line => new DraftLineInput(
                line.LineId,
                line.ProductId!.Value,
                line.Quantity!.Value,
                line.UnitPrice!.Value,
                line.DiscountType,
                line.DiscountAmount,
                line.DiscountPercent,
                line.NewPrice,
                line.Note))]);
    }

    internal sealed record CancelDraftBody(string? Reason);
}
