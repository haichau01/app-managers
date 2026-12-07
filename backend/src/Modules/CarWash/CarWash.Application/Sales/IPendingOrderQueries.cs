namespace CarWash.Application.Sales;

/// <summary>Phần đọc của đồng bộ đơn ngoại tuyến và đơn chờ xử lý (mục 4.10, M25).</summary>
public interface IPendingOrderQueries
{
    /// <summary>Máy của phiên đăng nhập; trống nếu phiên không còn.</summary>
    Task<SessionDevice?> FindSessionDeviceAsync(long sessionId, CancellationToken cancellationToken);

    /// <summary>Đơn chờ chủ tiệm xử lý, cũ nhất trước.</summary>
    Task<IReadOnlyList<PendingOrderSummary>> ListWaitingAsync(CancellationToken cancellationToken);

    Task<int> CountWaitingAsync(CancellationToken cancellationToken);

    Task<PendingOrderSummary?> FindAsync(long pendingOrderId, CancellationToken cancellationToken);
}

/// <summary>Máy đang dùng app: id và mã thiết bị (mục 9.3, thiet_bi) để ghép mã tạm T-&lt;mã&gt;-0001.</summary>
public sealed record SessionDevice(long DeviceId, string Code);

/// <summary>
/// Một đơn chờ ở M25: lý do vướng, số thực giữ và số máy chủ tính (mục 4.10, quy tắc 8), người bán, người gửi, máy.
/// <see cref="Payload"/> là nguyên văn đơn điện thoại gửi (giờ bán, khách, các dòng, khoản thanh toán), app tự đọc để hiện.
/// </summary>
public sealed record PendingOrderSummary(
    long Id,
    string TemporaryCode,
    string Status,
    string BlockReason,
    long AmountKept,
    long ServerAmountDue,
    string SellerName,
    string SenderName,
    string DeviceCode,
    DateTimeOffset CreatedAt,
    long? OrderId,
    string? Note,
    string Payload);
