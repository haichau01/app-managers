using System.Diagnostics;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>
/// Đơn bán khi mất mạng gửi lên lúc có kết nối (mục 4.10). <see cref="SellerId"/> là người bán trên máy; khác người gửi khi chủ
/// tiệm gửi hộ (quy tắc 10). <see cref="Payload"/> là nguyên văn thân yêu cầu, lưu vào đơn chờ nếu bị vướng (9.3).
/// </summary>
public sealed record OfflineCheckoutCommand(
    CheckoutCommand Checkout,
    long SellerId,
    string TemporaryCode,
    DateTimeOffset SoldAt,
    DateTimeOffset LastConnectedAt,
    string Payload);

/// <summary>Người gửi và máy đang gửi; máy lấy từ phiên đăng nhập.</summary>
public sealed record OfflineSender(long UserId, bool IsOwner, long DeviceId, string DeviceCode);

/// <summary>Kết quả đồng bộ một đơn như API gửi.</summary>
public static class OfflineCheckoutOutcomes
{
    /// <summary>Đã thành hoá đơn, kể cả lần gửi lại của đơn đã ghi.</summary>
    public const string Invoice = "INVOICE";

    /// <summary>Bị vướng, nằm ở Chờ xử lý (đang chờ, hoặc chủ tiệm đã ghi, đã bỏ).</summary>
    public const string Pending = "PENDING";
}

/// <summary>
/// <see cref="OrderId"/>: hoá đơn đã ghi (cả khi đơn chờ đã được ghi thành hoá đơn). Đơn chờ có id, trạng thái
/// (<see cref="PendingOrderStatuses"/>) và lý do vướng.
/// </summary>
public sealed record OfflineCheckoutResult(
    string Outcome,
    long? OrderId,
    long? PendingOrderId,
    string? PendingStatus,
    string? BlockReason);

/// <summary>Trạng thái đơn chờ như API gửi (từ vựng, phần "Giá trị enum").</summary>
public static class PendingOrderStatuses
{
    public const string Waiting = "WAITING";
    public const string Recorded = "RECORDED";
    public const string Discarded = "DISCARDED";

    public static string From(PendingOrderStatus status) => status switch
    {
        PendingOrderStatus.Waiting => Waiting,
        PendingOrderStatus.Recorded => Recorded,
        PendingOrderStatus.Discarded => Discarded,
        _ => throw new UnreachableException($"Chưa có chuỗi cho trạng thái {status}."),
    };
}
