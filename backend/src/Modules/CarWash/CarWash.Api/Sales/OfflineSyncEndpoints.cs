using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using AppManagers.Shared.Auth;
using CarWash.Application.Sales;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace CarWash.Api.Sales;

/// <summary>
/// Bán khi mất mạng (F48, F49; mục 4.10): giờ máy chủ và mã thiết bị để app đo lệch giờ, ghép mã tạm; nhận đơn ngoại tuyến;
/// đơn chờ xử lý (M25, chỉ chủ tiệm).
/// </summary>
internal static class OfflineSyncEndpoints
{
    private const long MaxOfflineBodyBytes = 64 * 1024;

    public static IEndpointRouteBuilder MapOfflineSyncEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/sales/sync-info", GetSyncInfoAsync);
        // Một đơn chỉ vài dòng; thân lớn bất thường không được lưu nguyên văn vào đơn chờ
        endpoints.MapPost("/orders/offline-checkout", OfflineCheckoutAsync).WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(MaxOfflineBodyBytes));

        var pending = endpoints.MapGroup("/pending-orders").RequireAuthorization(AuthorizationPolicies.Owner);
        pending.MapGet("", ListPendingAsync);
        pending.MapGet("/count", CountPendingAsync);
        pending.MapGet("/{pendingOrderId:long}", GetPendingAsync);
        pending.MapPost("/{pendingOrderId:long}/record", RecordPendingAsync);
        pending.MapPost("/{pendingOrderId:long}/discard", DiscardPendingAsync);

        return endpoints;
    }

    /// <summary>Giờ máy chủ lúc trả lời và mã thiết bị của phiên (mục 4.10, quy tắc 2, 3).</summary>
    private static async Task<IResult> GetSyncInfoAsync(ClaimsPrincipal user, IPendingOrderQueries queries, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        var device = await DeviceOfAsync(user, queries, cancellationToken);
        return Results.Ok(new SyncInfoResponse(device.Code, timeProvider.GetUtcNow()));
    }

    /// <summary>
    /// Một đơn bán khi mất mạng. Hợp lệ thì thành hoá đơn; bị vướng thì vào Chờ xử lý. Gửi lại cùng mã lần thanh toán trả kết
    /// quả cũ. Nguyên văn thân yêu cầu được lưu vào đơn chờ (9.3).
    /// </summary>
    private static async Task<IResult> OfflineCheckoutAsync(
        JsonElement body,
        ClaimsPrincipal user,
        IOptions<JsonOptions> jsonOptions,
        IPendingOrderQueries queries,
        OfflineCheckoutHandler handler,
        CancellationToken cancellationToken)
    {
        // Kestrel đã chặn theo RequestSizeLimit; kiểm tra lại vì nguyên văn được lưu vào đơn chờ
        var payload = body.GetRawText();
        if (payload.Length > MaxOfflineBodyBytes)
        {
            return Results.Problem(statusCode: StatusCodes.Status413PayloadTooLarge, title: "Đơn quá lớn.");
        }

        var offline = ReadBody(body, jsonOptions.Value.SerializerOptions);
        if (offline is null)
        {
            return Invalid("Thân yêu cầu không đúng dạng đơn ngoại tuyến.");
        }

        if (Validate(offline) is { } invalid)
        {
            return invalid;
        }

        var device = await DeviceOfAsync(user, queries, cancellationToken);
        var actor = SalesActors.From(user);
        var sender = new OfflineSender(actor.UserId, actor.IsOwner, device.DeviceId, device.Code);
        var command = new OfflineCheckoutCommand(
            offline.Checkout!.ToCommand(),
            offline.SellerId!.Value,
            offline.TemporaryCode!.Trim(),
            // Npgsql chỉ ghi timestamptz với giờ UTC; điện thoại có thể gửi kèm độ lệch +07:00
            offline.SoldAt!.Value.ToUniversalTime(),
            offline.LastConnectedAt!.Value.ToUniversalTime(),
            payload);
        return Results.Ok(await handler.HandleAsync(command, sender, cancellationToken));
    }

    private static async Task<IResult> ListPendingAsync(IPendingOrderQueries queries, CancellationToken cancellationToken) =>
        Results.Ok(await queries.ListWaitingAsync(cancellationToken));

    private static async Task<IResult> CountPendingAsync(IPendingOrderQueries queries, CancellationToken cancellationToken) =>
        Results.Ok(new PendingCountResponse(await queries.CountWaitingAsync(cancellationToken)));

    private static async Task<IResult> GetPendingAsync(long pendingOrderId, IPendingOrderQueries queries, CancellationToken cancellationToken) =>
        await queries.FindAsync(pendingOrderId, cancellationToken) is { } pending
            ? Results.Ok(pending)
            : Results.NotFound();

    /// <summary>Ghi thành hoá đơn (quy tắc 6, 8). Không gửi <c>payments</c> thì dùng các khoản của đơn gốc.</summary>
    private static async Task<IResult> RecordPendingAsync(
        long pendingOrderId,
        RecordPendingBody body,
        ClaimsPrincipal user,
        IOptions<JsonOptions> jsonOptions,
        IPendingOrderQueries queries,
        PendingOrderService service,
        CancellationToken cancellationToken)
    {
        if (body.Payments is { } payments && payments.Any(payment => payment.PaymentMethodId is null || payment.Amount is null))
        {
            return Invalid("Mỗi khoản cần hình thức và số tiền.");
        }

        if (await queries.FindAsync(pendingOrderId, cancellationToken) is not { } pending)
        {
            return Results.NotFound();
        }

        // Đơn chờ chỉ có từ đơn đã qua kiểm tra dạng ở OfflineCheckoutAsync
        var original = ReadBody(JsonDocument.Parse(pending.Payload).RootElement, jsonOptions.Value.SerializerOptions)!;
        var command = new RecordPendingOrderCommand(
            pendingOrderId,
            original.Checkout!.ToCommand(),
            (body.SoldAt ?? original.SoldAt!.Value).ToUniversalTime(),
            original.LastConnectedAt!.Value.ToUniversalTime(),
            body.Payments?.Select(payment => new PaymentInput(payment.PaymentMethodId!.Value, payment.FundId, payment.Amount!.Value)).ToList());
        var orderId = await service.RecordAsync(command, SalesActors.From(user).UserId, cancellationToken);
        return Results.Ok(new RecordedPendingResponse(orderId));
    }

    private static async Task<IResult> DiscardPendingAsync(
        long pendingOrderId,
        DiscardPendingBody body,
        ClaimsPrincipal user,
        PendingOrderService service,
        CancellationToken cancellationToken)
    {
        await service.DiscardAsync(pendingOrderId, body.Reason ?? string.Empty, SalesActors.From(user).UserId, cancellationToken);
        return Results.NoContent();
    }

    private static OfflineCheckoutBody? ReadBody(JsonElement body, JsonSerializerOptions options)
    {
        try
        {
            return body.Deserialize<OfflineCheckoutBody>(options);
        }
        catch (JsonException)
        {
            // Sai kiểu dữ liệu: báo 400 như khi ASP.NET tự đọc thân yêu cầu
            return null;
        }
    }

    private static IResult? Validate(OfflineCheckoutBody body)
    {
        if (body.Checkout is null || body.SellerId is null || string.IsNullOrWhiteSpace(body.TemporaryCode) || body.SoldAt is null || body.LastConnectedAt is null)
        {
            return Invalid("Cần checkout, sellerId, temporaryCode, soldAt, lastConnectedAt.");
        }

        return OrderEndpoints.Validate(body.Checkout);
    }

    private static async Task<SessionDevice> DeviceOfAsync(ClaimsPrincipal user, IPendingOrderQueries queries, CancellationToken cancellationToken)
    {
        var sessionId = long.Parse(
            user.FindFirstValue(SessionClaimTypes.SessionId) ?? throw new InvalidOperationException("Phiên đăng nhập thiếu id phiên."),
            CultureInfo.InvariantCulture);

        // Phiên đã qua kiểm tra đăng nhập nên luôn còn máy
        return await queries.FindSessionDeviceAsync(sessionId, cancellationToken)
            ?? throw new InvalidOperationException("Phiên đăng nhập không có máy.");
    }

    private static IResult Invalid(string rule) => Results.ValidationProblem(new Dictionary<string, string[]> { ["body"] = [rule] });

    internal sealed record SyncInfoResponse(string DeviceCode, DateTimeOffset ServerTime);

    internal sealed record PendingCountResponse(int Count);

    internal sealed record RecordedPendingResponse(long OrderId);

    /// <summary>
    /// Đơn ngoại tuyến: thân thanh toán như /orders/checkout, người bán trên máy, mã tạm, giờ bán đã chỉnh, giờ máy chủ của lần
    /// kết nối trước lúc bán (mục 4.10).
    /// </summary>
    internal sealed record OfflineCheckoutBody(
        OrderEndpoints.CheckoutBody? Checkout,
        long? SellerId,
        string? TemporaryCode,
        DateTimeOffset? SoldAt,
        DateTimeOffset? LastConnectedAt);

    /// <summary>Chủ tiệm chọn lại hình thức, tài khoản hoặc giờ bán nếu đó là chỗ vướng (quy tắc 6).</summary>
    internal sealed record RecordPendingBody(IReadOnlyList<OrderEndpoints.PaymentBody>? Payments, DateTimeOffset? SoldAt);

    internal sealed record DiscardPendingBody(string? Reason);
}
