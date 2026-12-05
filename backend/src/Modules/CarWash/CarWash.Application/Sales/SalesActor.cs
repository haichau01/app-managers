namespace CarWash.Application.Sales;

/// <summary>
/// Người đang bán, để kiểm tra quyền theo dữ liệu ở Application (mục 6 thiết kế source base): thu ngân chỉ xem hoá đơn
/// hôm nay, chủ tiệm xem mọi ngày. Api dựng từ phiên đăng nhập.
/// </summary>
public sealed record SalesActor(long UserId, bool IsOwner);
