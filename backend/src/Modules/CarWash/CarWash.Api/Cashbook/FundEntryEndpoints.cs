using AppManagers.Shared.Auth;
using CarWash.Application.Cashbook;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Cashbook;

/// <summary>Phiếu thu, chi, chuyển quỹ tạo tay và huỷ phiếu (M14; F27, F28): chỉ chủ tiệm (bảng 2.2).</summary>
internal static class FundEntryEndpoints
{
    public static IEndpointRouteBuilder MapFundEntryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var fundEntries = endpoints.MapGroup("/fund-entries").RequireAuthorization(AuthorizationPolicies.Owner);

        fundEntries.MapPost("", CreateAsync);
        fundEntries.MapPost("/{fundEntryId:long}/cancel", CancelAsync);

        return endpoints;
    }

    /// <summary>Gửi lại cùng mã chống trùng và cùng nội dung trả phiếu đã ghi, không ghi lần hai (NT19).</summary>
    private static async Task<IResult> CreateAsync(CreateBody body, ManualFundEntryService service, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(body.IdempotencyKey))
        {
            errors["idempotencyKey"] = ["Thiếu mã chống trùng."];
        }

        if (body.Kind is not { } kind || !ManualFundEntryKinds.IsKnown(kind))
        {
            errors["kind"] = ["Loại phiếu là OTHER_IN, OTHER_OUT hoặc FUND_TRANSFER."];
        }

        if (body.Amount is null)
        {
            errors["amount"] = ["Thiếu số tiền."];
        }

        if (body.FundId is null)
        {
            errors["fundId"] = ["Thiếu quỹ."];
        }

        if (body.Kind == ManualFundEntryKinds.FundTransfer && body.ToFundId is null)
        {
            errors["toFundId"] = ["Chuyển quỹ cần quỹ nhận."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var input = new ManualFundEntryInput(
            body.IdempotencyKey!,
            body.Kind!,
            body.Amount!.Value,
            body.FundId!.Value,
            body.Kind == ManualFundEntryKinds.FundTransfer ? body.ToFundId : null,
            body.Description,
            body.OccurredAt);
        return Results.Ok(await service.CreateAsync(input, cancellationToken));
    }

    private static async Task<IResult> CancelAsync(long fundEntryId, CancelBody? body, ManualFundEntryService service, CancellationToken cancellationToken)
    {
        await service.CancelAsync(fundEntryId, body?.Reason ?? "", cancellationToken);
        return Results.NoContent();
    }

    /// <summary>Form M14. Thiếu <c>occurredAt</c> thì lấy giờ máy chủ; có là ghi lùi ngày.</summary>
    internal sealed record CreateBody(
        string? IdempotencyKey,
        string? Kind,
        long? Amount,
        long? FundId,
        long? ToFundId,
        string? Description,
        DateTimeOffset? OccurredAt);

    internal sealed record CancelBody(string? Reason);
}
