using AppManagers.Shared.Auth;
using CarWash.Application.Cashbook;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Cashbook;

/// <summary>Giao dịch sổ quỹ (M12), chi tiết phiếu, phiếu tạo tay và huỷ phiếu (M14; F25, F27, F28): chỉ chủ tiệm (bảng 2.2).</summary>
internal static class FundEntryEndpoints
{
    public static IEndpointRouteBuilder MapFundEntryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var fundEntries = endpoints.MapGroup("/fund-entries").RequireAuthorization(AuthorizationPolicies.Owner);

        fundEntries.MapGet("", ListAsync);
        fundEntries.MapGet("/{fundEntryId:long}", GetAsync);
        fundEntries.MapPost("", CreateAsync);
        fundEntries.MapPost("/{fundEntryId:long}/cancel", CancelAsync);

        return endpoints;
    }

    /// <param name="scope">Tab: CASH, BANK_ACCOUNTS hoặc TOTAL.</param>
    /// <param name="from">Ngày bắt đầu, dạng 2026-12-01, theo giờ Việt Nam.</param>
    /// <param name="to">Ngày kết thúc, gồm trọn ngày đó.</param>
    /// <param name="fundId">Lọc một quỹ trong tab.</param>
    /// <param name="kind">Lọc loại giao dịch, như SALE, OTHER_OUT.</param>
    /// <param name="page">Trang, từ 1.</param>
    /// <param name="pageSize">Số dòng mỗi trang, mặc định 50; máy tính gửi số dòng vừa một màn.</param>
    private static async Task<IResult> ListAsync(
        string? scope,
        DateOnly? from,
        DateOnly? to,
        long? fundId,
        string? kind,
        int? page,
        int? pageSize,
        FundEntryViewService service,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (scope is null || !FundScopes.IsKnown(scope))
        {
            errors["scope"] = ["Tab là CASH, BANK_ACCOUNTS hoặc TOTAL."];
        }

        if (from is null || to is null)
        {
            errors["query"] = ["Cần ngày from, to."];
        }

        if (kind is not null && !FundEntryKinds.IsKnown(kind))
        {
            errors["kind"] = ["Loại giao dịch không có."];
        }

        if (!ListQuery.IsValidPage(page, pageSize))
        {
            errors["page"] = [$"Cần {ListQuery.PageRule}."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var filter = new FundEntryListFilter(scope!, from!.Value, to!.Value, fundId, kind, ListQuery.PageOf(page, pageSize));
        return Results.Ok(await service.ListAsync(filter, cancellationToken));
    }

    private static Task<FundEntryDetail> GetAsync(long fundEntryId, FundEntryViewService service, CancellationToken cancellationToken) =>
        service.GetAsync(fundEntryId, cancellationToken);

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
            body.Kind == ManualFundEntryKinds.OtherOut ? body.ExpenseTypeId : null,
            body.Description,
            body.OccurredAt);
        return Results.Ok(await service.CreateAsync(input, cancellationToken));
    }

    private static async Task<IResult> CancelAsync(long fundEntryId, CancelBody? body, ManualFundEntryService service, CancellationToken cancellationToken)
    {
        await service.CancelAsync(fundEntryId, body?.Reason ?? "", cancellationToken);
        return Results.NoContent();
    }

    /// <summary>Form M14. Thiếu <c>occurredAt</c> thì lấy giờ máy chủ; có là ghi lùi ngày. <c>expenseTypeId</c> chỉ dùng khi chi; bản app cũ không gửi.</summary>
    internal sealed record CreateBody(
        string? IdempotencyKey,
        string? Kind,
        long? Amount,
        long? FundId,
        long? ToFundId,
        long? ExpenseTypeId,
        string? Description,
        DateTimeOffset? OccurredAt);

    internal sealed record CancelBody(string? Reason);
}
