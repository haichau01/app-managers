namespace Rental.Application.Reports;

/// <summary>Doanh thu theo khoản (PM13). <paramref name="Other"/> là khoản cộng trừ khoản trừ, ví dụ bồi thường; có thể âm.</summary>
public sealed record RevenueBreakdown(long Rent, long Electricity, long Water, long Service, long Other)
{
    public long Total => Rent + Electricity + Water + Service + Other;
}

/// <summary>Số của một khu trong một tháng (PF07, PF17; 17.5 quy tắc 19, 24–27).</summary>
/// <param name="IsDeleted">Khu đã xoá mềm (PF25): có trong báo cáo mọi khu nhưng không mở được.</param>
/// <param name="Revenue">Theo kỳ hoá đơn, không tính hoá đơn huỷ.</param>
/// <param name="ReceivedAmount">Tiền phòng đã thu và phần trừ cọc, theo ngày thu trong tháng; khác doanh thu.</param>
/// <param name="DebtAmount">Còn nợ tới lúc xem của các hoá đơn kỳ này.</param>
/// <param name="ExpenseAmount">Phiếu chi loại Chi phí, theo ngày của phiếu.</param>
/// <param name="DepositHeld">Cọc đang giữ lúc xem, không theo tháng.</param>
public sealed record PropertyReport(
    long PropertyId,
    string PropertyCode,
    string PropertyName,
    bool IsDeleted,
    RevenueBreakdown Revenue,
    int BillCount,
    long ReceivedAmount,
    long DebtAmount,
    long ExpenseAmount,
    long DepositHeld)
{
    public long Profit => Revenue.Total - ExpenseAmount;
}

/// <summary>Tổng các khu luôn bằng cộng từng khu (PNT07), nên cộng từ chính các dòng đang hiện.</summary>
public sealed record AllPropertiesReport(string Period, IReadOnlyList<PropertyReport> Properties);

/// <summary>Tổng quan khu trong tháng này và việc cần làm (PF18, PF19; PM01).</summary>
/// <param name="RentableRoomCount">Tổng phòng không tính Đang sửa, là mẫu số của tỷ lệ lấp đầy.</param>
/// <param name="FundBalance">Tổng số dư mọi quỹ của khu.</param>
/// <param name="UnreadRoomCount">Phòng đang thuê chưa chốt chỉ số tháng này.</param>
/// <param name="BillingDay">Null là ngày cuối tháng.</param>
/// <param name="IndebtedRooms">Phòng mà khách đang thuê còn nợ, ở bất kỳ tháng nào; khớp danh sách phòng (17.5 quy tắc 12).</param>
/// <param name="ExpiringLeases">Hợp đồng hết hạn trong 30 ngày tới hoặc đã quá hạn mà khách còn ở.</param>
public sealed record PropertyOverview(
    string Period,
    PropertyReport Report,
    int OccupiedRoomCount,
    int RentableRoomCount,
    long FundBalance,
    int UnreadRoomCount,
    int? BillingDay,
    IReadOnlyList<IndebtedRoom> IndebtedRooms,
    IReadOnlyList<ExpiringLease> ExpiringLeases,
    IReadOnlyList<VacantRoom> VacantRooms);

public sealed record IndebtedRoom(long RoomId, string RoomCode, long DebtAmount);

public sealed record ExpiringLease(long RoomId, string RoomCode, DateOnly EndDate);

public sealed record VacantRoom(long RoomId, string RoomCode);
