using AppManagers.Shared.Auth;
using CarWash.Application.Inventory;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Inventory;

/// <summary>Phiếu nhập hàng, kiểm kho, tồn ban đầu (F45, F46, M24): chỉ chủ tiệm (bảng 2.2).</summary>
internal static class StockDocumentEndpoints
{
    public static IEndpointRouteBuilder MapStockDocumentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var stockDocuments = endpoints.MapGroup("/stock-documents").RequireAuthorization(AuthorizationPolicies.Owner);

        stockDocuments.MapGet("/{stockDocumentId:long}", GetAsync);
        stockDocuments.MapPost("", CreateAsync);
        stockDocuments.MapPost("/{stockDocumentId:long}/cancel", CancelAsync);

        return endpoints;
    }

    private static Task<StockDocumentDetail> GetAsync(long stockDocumentId, StockViewService service, CancellationToken cancellationToken) =>
        service.GetStockDocumentAsync(stockDocumentId, cancellationToken);

    /// <summary>Gửi lại cùng mã chống trùng và cùng nội dung trả phiếu đã ghi, không ghi kho lần hai (NT19).</summary>
    private static async Task<IResult> CreateAsync(CreateBody body, StockDocumentService service, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(body.IdempotencyKey))
        {
            errors["idempotencyKey"] = ["Thiếu mã chống trùng."];
        }

        var kind = body.Kind;
        if (kind is null || !StockDocumentKinds.IsKnown(kind))
        {
            errors["kind"] = ["Loại phiếu là PURCHASE, STOCKTAKE hoặc OPENING."];
        }
        else if (kind != StockDocumentKinds.Purchase && (body.FundId is not null || body.SupplierName is not null))
        {
            errors["fundId"] = ["Chỉ phiếu nhập có nhà cung cấp và trả tiền từ quỹ."];
        }

        var lines = body.Lines ?? [];
        for (var index = 0; index < lines.Count; index++)
        {
            AddLineErrors(errors, $"lines[{index}]", lines[index], kind);
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var input = new StockDocumentInput(
            body.IdempotencyKey!,
            kind!,
            body.SupplierName,
            body.Note,
            body.FundId,
            [.. lines.Select(line => new StockDocumentLineInput(line.ProductId!.Value, line.Quantity!.Value, line.UnitPrice ?? 0, line.BookQuantity))]);
        return Results.Ok(await service.CreateAsync(input, cancellationToken));
    }

    // Không có giá trị mặc định: lỡ thiếu trường thì không được thành số lượng hay giá 0
    private static void AddLineErrors(Dictionary<string, string[]> errors, string path, LineBody line, string? kind)
    {
        if (line.ProductId is null)
        {
            errors[$"{path}.productId"] = ["Thiếu hàng."];
        }

        if (line.Quantity is null)
        {
            errors[$"{path}.quantity"] = ["Thiếu số lượng."];
        }

        if (kind == StockDocumentKinds.Stocktake ? line.UnitPrice is not null : line.UnitPrice is null)
        {
            errors[$"{path}.unitPrice"] = [kind == StockDocumentKinds.Stocktake ? "Kiểm kho không có giá." : "Thiếu giá một đơn vị."];
        }

        if (kind != StockDocumentKinds.Purchase && line.BookQuantity is null)
        {
            errors[$"{path}.bookQuantity"] = ["Thiếu tồn sổ."];
        }
    }

    /// <summary>Chỉ huỷ phiếu nhập (6.6 quy tắc 7).</summary>
    private static async Task<IResult> CancelAsync(long stockDocumentId, CancelBody? body, StockDocumentService service, CancellationToken cancellationToken)
    {
        await service.CancelAsync(stockDocumentId, body?.Reason ?? "", cancellationToken);
        return Results.NoContent();
    }

    internal sealed record CancelBody(string? Reason);

    /// <summary>Form M24.</summary>
    internal sealed record CreateBody(string? IdempotencyKey, string? Kind, string? SupplierName, string? Note, long? FundId, IReadOnlyList<LineBody>? Lines);

    /// <summary>Kiểm kho, tồn ban đầu: <c>quantity</c> là số đếm, <c>bookQuantity</c> là tồn sổ app đang thấy.</summary>
    internal sealed record LineBody(long? ProductId, decimal? Quantity, long? UnitPrice, decimal? BookQuantity);
}
