using System.Security.Claims;
using AppManagers.Shared.Auth;
using CarWash.Application.Catalog;
using CarWash.Application.Sales;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Sales;

/// <summary>
/// Đơn hàng: lưu tạm, xem, huỷ đơn lưu tạm (F14, F23, F24). Cả hai vai trò; quyền theo ngày của thu ngân ở Application
/// (bảng 2.2). Không trả giá vốn cho ai.
/// </summary>
internal static class OrderEndpoints
{
    // Đơn của tiệm rửa xe ít dòng; giới hạn để một yêu cầu lạ không làm máy chủ tính quá lâu
    private const int MaxLines = 200;

    // M06 chia vài khoản; giới hạn để một yêu cầu không ghi hàng nghìn phiếu thu trong một transaction
    private const int MaxPayments = 20;

    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var orders = endpoints.MapGroup("/orders");

        orders.MapPost("/drafts", SaveDraftAsync);
        orders.MapPost("/checkout", CheckoutAsync);
        orders.MapGet("", ListAsync);
        orders.MapGet("/{orderId:long}", GetAsync);
        orders.MapPost("/{orderId:long}/cancel-draft", CancelDraftAsync);

        // Bảng 2.2: huỷ hoá đơn, Huỷ và tạo lại chỉ chủ tiệm
        var ownerOnly = orders.MapGroup("/{orderId:long}").RequireAuthorization(AuthorizationPolicies.Owner);
        ownerOnly.MapGet("/fund-entries", ListFundEntriesAsync);
        ownerOnly.MapPost("/cancel-invoice", CancelInvoiceAsync);
        ownerOnly.MapPost("/cancel-and-recreate", CancelAndRecreateAsync);

        // Bảng 2.2: xoá, khôi phục hoá đơn (F54) chỉ cấp cao nhất và quản trị
        orders.MapGet("/trash", ListTrashAsync).RequireAuthorization(AuthorizationPolicies.SuperAdmin);
        orders.MapDelete("/{orderId:long}", MoveToTrashAsync).RequireAuthorization(AuthorizationPolicies.SuperAdmin);
        orders.MapPost("/{orderId:long}/restore", RestoreAsync).RequireAuthorization(AuthorizationPolicies.SuperAdmin);

        return endpoints;
    }

    private static Task<IReadOnlyList<DeletedInvoice>> ListTrashAsync(InvoiceTrashService service, CancellationToken cancellationToken) =>
        service.ListAsync(cancellationToken);

    /// <param name="confirmedCode">Mã hoá đơn người dùng gõ lại để chắc là xoá đúng hoá đơn.</param>
    private static async Task<IResult> MoveToTrashAsync(
        long orderId, string? confirmedCode, ClaimsPrincipal user, InvoiceTrashService service, CancellationToken cancellationToken)
    {
        await service.MoveToTrashAsync(orderId, confirmedCode, SalesActors.From(user), cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> RestoreAsync(long orderId, InvoiceTrashService service, CancellationToken cancellationToken)
    {
        await service.RestoreAsync(orderId, cancellationToken);
        return Results.NoContent();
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
        var orderId = await handler.HandleAsync(body.ToInput(), actor, cancellationToken);
        return Results.Ok(await view.GetAsync(orderId, actor, cancellationToken));
    }

    private static async Task<IResult> CheckoutAsync(
        CheckoutBody body,
        ClaimsPrincipal user,
        CheckoutHandler handler,
        OrderViewService view,
        CancellationToken cancellationToken)
    {
        if (Validate(body) is { } invalid)
        {
            return invalid;
        }

        var actor = SalesActors.From(user);
        var result = await handler.HandleAsync(body.ToCommand(), actor, cancellationToken);
        return Results.Ok(await view.GetCheckoutResultAsync(result, actor, cancellationToken));
    }

    /// <param name="from">Ngày bắt đầu, dạng 2026-12-01, theo giờ Việt Nam.</param>
    /// <param name="to">Ngày kết thúc, gồm trọn ngày đó.</param>
    /// <param name="filter">Tab Hoá đơn: ALL (mặc định) hoặc OWING (chỉ hoá đơn còn nợ).</param>
    private static async Task<IResult> ListAsync(
        string? tab,
        DateOnly? from,
        DateOnly? to,
        string? search,
        long? paymentMethodId,
        string? filter,
        int? page,
        int? pageSize,
        ClaimsPrincipal user,
        OrderListService service,
        CancellationToken cancellationToken)
    {
        var selectedTab = tab ?? OrderListTabs.Invoices;
        var selectedFilter = filter ?? OrderListFilters.All;
        if (!OrderListTabs.IsKnown(selectedTab) || !OrderListFilters.IsKnown(selectedFilter) || from is null || to is null || !ListQuery.IsValidPage(page, pageSize) || !ListQuery.IsValidSearch(search))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["query"] = [$"Cần tab INVOICES, DRAFTS hoặc CANCELLED; bộ lọc ALL hoặc OWING; ngày from, to; {ListQuery.PageRule}; từ khoá tối đa {ListQuery.MaxSearchLength} ký tự."],
            });
        }

        var listFilter = new OrderListFilter(
            selectedTab,
            from.Value,
            to.Value,
            search,
            paymentMethodId,
            ListQuery.PageOf(page, pageSize),
            IsOwingOnly: selectedFilter == OrderListFilters.Owing);
        return Results.Ok(await service.ListAsync(listFilter, SalesActors.From(user), cancellationToken));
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

    internal static IResult? Validate(CheckoutBody body)
    {
        var errors = OrderErrors(body.Order);
        if (string.IsNullOrWhiteSpace(body.PaymentAttemptId))
        {
            errors["paymentAttemptId"] = ["Thiếu mã lần thanh toán."];
        }

        if (body.ExpectedAmountDue is null)
        {
            errors["expectedAmountDue"] = ["Thiếu số phải trả app đang hiện."];
        }

        if (body.Payments is null || body.Payments.Any(payment => payment.PaymentMethodId is null || payment.Amount is null))
        {
            errors["payments"] = ["Mỗi khoản cần hình thức và số tiền."];
        }
        else if (body.Payments.Count > MaxPayments)
        {
            errors["payments"] = [$"Tối đa {MaxPayments} khoản thanh toán."];
        }

        return errors.Count == 0 ? null : Results.ValidationProblem(errors);
    }

    private static IResult? Validate(SaveDraftBody body)
    {
        var errors = OrderErrors(body);
        return errors.Count == 0 ? null : Results.ValidationProblem(errors);
    }

    private static Task<IReadOnlyList<OrderFundEntry>> ListFundEntriesAsync(long orderId, ISalesQueries queries, CancellationToken cancellationToken) =>
        queries.ListOrderFundEntriesAsync(orderId, cancellationToken);

    private static async Task<IResult> CancelInvoiceAsync(
        long orderId,
        CancelInvoiceBody body,
        ClaimsPrincipal user,
        CancelInvoiceHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.CancelAsync(orderId, body.Reason ?? "", SalesActors.From(user), cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> CancelAndRecreateAsync(
        long orderId,
        CancelInvoiceBody body,
        ClaimsPrincipal user,
        CancelInvoiceHandler handler,
        OrderViewService view,
        CancellationToken cancellationToken)
    {
        var actor = SalesActors.From(user);
        var newOrderId = await handler.CancelAndRecreateAsync(orderId, body.Reason ?? "", actor, cancellationToken);
        return Results.Ok(await view.GetAsync(newOrderId, actor, cancellationToken));
    }

    // Kiểm tra hình thức: thiếu trường, kiểu lạ là lỗi phía app
    private static Dictionary<string, string[]> OrderErrors(SaveDraftBody? body)
    {
        var errors = new Dictionary<string, string[]>();
        if (body is null)
        {
            errors["order"] = ["Thiếu nội dung đơn."];
            return errors;
        }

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
                errors[$"lines[{index}]"] = ["Dòng thiếu hàng hoá, số lượng hoặc đơn giá."];
            }
            else if (line.DiscountType is { } discountType && !LineDiscountTypes.IsKnown(discountType))
            {
                errors[$"lines[{index}].discountType"] = ["Kiểu giảm là AMOUNT, PERCENT hoặc NEW_PRICE."];
            }
        }

        return errors;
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
        // Chỉ gọi sau kiểm tra OrderErrors
        public OrderInput ToInput() => new(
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

    internal sealed record PaymentBody(long? PaymentMethodId, long? FundId, long? Amount);

    /// <summary>
    /// Thanh toán: nội dung đơn app đang giữ, mã lần thanh toán, số phải trả app đang hiện, các khoản; khách ghi nợ phần còn
    /// thiếu nếu bật Ghi nợ.
    /// </summary>
    internal sealed record CheckoutBody(
        SaveDraftBody? Order,
        string? PaymentAttemptId,
        long? ExpectedAmountDue,
        IReadOnlyList<PaymentBody>? Payments,
        long? DebtCustomerId)
    {
        // Chỉ gọi sau Validate
        public CheckoutCommand ToCommand() => new(
            Order!.ToInput(),
            PaymentAttemptId!.Trim(),
            ExpectedAmountDue!.Value,
            [.. Payments!.Select(payment => new PaymentInput(payment.PaymentMethodId!.Value, payment.FundId, payment.Amount!.Value))],
            DebtCustomerId);
    }

    internal sealed record CancelDraftBody(string? Reason);

    /// <summary>Lý do bắt buộc 3–200 ký tự (M09); thiếu thì coi như trống, miền báo lỗi.</summary>
    internal sealed record CancelInvoiceBody(string? Reason);
}
