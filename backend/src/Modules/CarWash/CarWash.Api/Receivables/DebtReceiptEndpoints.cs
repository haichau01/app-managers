using AppManagers.Shared.Auth;
using CarWash.Application.Receivables;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Receivables;

/// <summary>Thu nợ (F42, M22): cả hai vai trò; huỷ phiếu thu nợ chỉ chủ tiệm (bảng 2.2).</summary>
internal static class DebtReceiptEndpoints
{
    public static IEndpointRouteBuilder MapDebtReceiptEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var debtReceipts = endpoints.MapGroup("/debt-receipts");

        debtReceipts.MapPost("", CollectAsync);
        debtReceipts.MapPost("/{debtReceiptId:long}/cancel", CancelAsync).RequireAuthorization(AuthorizationPolicies.Owner);

        return endpoints;
    }

    /// <summary>Gửi lại cùng mã chống trùng và cùng nội dung trả phiếu đã ghi, không thu lần hai (NT19).</summary>
    private static async Task<IResult> CollectAsync(CollectBody body, DebtCollectionService service, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(body.IdempotencyKey))
        {
            errors["idempotencyKey"] = ["Thiếu mã chống trùng."];
        }

        if (body.CustomerId is null)
        {
            errors["customerId"] = ["Thiếu khách."];
        }

        if (body.PaymentMethodId is null)
        {
            errors["paymentMethodId"] = ["Thiếu hình thức."];
        }

        if (body.Received is null)
        {
            errors["received"] = ["Thiếu số tiền."];
        }

        if (body.AllocationMode is not { } mode || !AllocationModes.IsKnown(mode))
        {
            errors["allocationMode"] = ["Cách trừ là OLDEST_FIRST hoặc SINGLE_INVOICE."];
        }
        else if (mode == AllocationModes.SingleInvoice && body.OrderId is null)
        {
            errors["orderId"] = ["Trừ vào một hoá đơn thì cần hoá đơn."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var input = new DebtCollectionInput(
            body.IdempotencyKey!,
            body.CustomerId!.Value,
            body.PaymentMethodId!.Value,
            body.FundId,
            body.Received!.Value,
            body.AllocationMode!,
            body.AllocationMode == AllocationModes.SingleInvoice ? body.OrderId : null);
        return Results.Ok(await service.CollectAsync(input, cancellationToken));
    }

    /// <summary>Chỉ chủ tiệm (M22).</summary>
    private static async Task<IResult> CancelAsync(
        long debtReceiptId,
        CancelBody? body,
        DebtReceiptCancellationService service,
        CancellationToken cancellationToken)
    {
        await service.CancelAsync(debtReceiptId, body?.Reason ?? "", cancellationToken);
        return Results.NoContent();
    }

    internal sealed record CancelBody(string? Reason);

    /// <summary>Form M22. <c>received</c>: tiền mặt khách đưa hoặc số tiền chuyển.</summary>
    internal sealed record CollectBody(
        string? IdempotencyKey,
        long? CustomerId,
        long? PaymentMethodId,
        long? FundId,
        long? Received,
        string? AllocationMode,
        long? OrderId);
}
