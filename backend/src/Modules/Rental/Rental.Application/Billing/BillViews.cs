using Rental.Application.Common;
using Rental.Domain.Billing;
using Rental.Domain.Leasing;

namespace Rental.Application.Billing;

/// <summary>Bảng chốt chỉ số của một kỳ (PM08). Giá là giá hiện tại của khu, để app tính tạm.</summary>
/// <param name="Period">Dạng 2026-12.</param>
/// <param name="WaterPricing">PER_CUBIC_METER, PER_PERSON hoặc PER_ROOM; chỉ PER_CUBIC_METER mới chốt số nước.</param>
public sealed record MeterSheet(
    string Period, long ElectricityPrice, string WaterPricing, long WaterPrice, IReadOnlyList<MeterSheetRow> Rows);

/// <param name="Previous">Số cũ: lần chốt liền trước của hợp đồng, hoặc lúc nhận phòng.</param>
/// <param name="Current">Số đã chốt của kỳ; null khi chưa chốt.</param>
/// <param name="BillId">Hoá đơn chưa huỷ của kỳ; null khi chưa có.</param>
/// <param name="IsLocked">Không sửa chỉ số được: đã có hoá đơn kỳ này, hoặc đã chốt kỳ sau.</param>
public sealed record MeterSheetRow(
    long LeaseId,
    long RoomId,
    string RoomCode,
    string MainTenantName,
    PreviousReadingView Previous,
    CurrentReadingView? Current,
    long? BillId,
    bool IsLocked);

public sealed record PreviousReadingView(DateOnly ReadOn, decimal ElectricityReading, decimal? WaterReading);

public sealed record CurrentReadingView(MeterView Electricity, MeterView? Water)
{
    public static CurrentReadingView Of(MeterReading reading) => new(
        new MeterView(reading.ElectricityReading, reading.ElectricityOldMeterFinal, reading.ElectricityNewMeterStart),
        reading.WaterReading is { } water ? new MeterView(water, reading.WaterOldMeterFinal, reading.WaterNewMeterStart) : null);
}

/// <param name="OldMeterFinal">Số cuối đồng hồ cũ và số đầu đồng hồ mới chỉ có khi thay đồng hồ trong kỳ.</param>
public sealed record MeterView(decimal? Reading, decimal? OldMeterFinal, decimal? NewMeterStart)
{
    internal MeterInput ToInput() => new(Reading, OldMeterFinal, NewMeterStart);
}

/// <param name="Period">Dạng 2026-12.</param>
public sealed record NewBillsInput(string? Period, IReadOnlyList<LeaseReadingInput>? Readings);

/// <param name="Water">Chỉ cần khi khu tính nước theo khối.</param>
public sealed record LeaseReadingInput(long LeaseId, MeterView? Electricity, MeterView? Water);

public sealed record BillReference(long Id, string Code);

/// <param name="Adjustments">Toàn bộ khoản cộng, khoản trừ của hoá đơn; khoản không có trong danh sách thì bị bỏ.</param>
/// <param name="TotalAmount">Tổng hoá đơn mà người dùng đang thấy; khác số đang lưu thì từ chối để xem lại.</param>
public sealed record BillAdjustmentsInput(long? TotalAmount, IReadOnlyList<BillAdjustmentInput>? Adjustments);

/// <param name="Kind">ADDITION hoặc DEDUCTION.</param>
public sealed record BillAdjustmentInput(string? Kind, string? Description, long? Amount)
{
    internal BillAdjustment ToAdjustment() => Kind switch
    {
        "ADDITION" => BillAdjustment.CreateAddition(Description, Amount),
        "DEDUCTION" => BillAdjustment.CreateDeduction(Description, Amount),
        _ => throw BillingErrors.InvalidAdjustment(),
    };
}

/// <param name="PaidAmount">Đã thu và đã trừ cọc, không tính phiếu đã huỷ.</param>
/// <param name="DebtAmount">Còn nợ (17.5 quy tắc 12); 0 khi hoá đơn đã huỷ.</param>
/// <param name="Status">ACTIVE hoặc CANCELLED.</param>
public sealed record BillListItem(
    long Id,
    string Code,
    string RoomCode,
    string MainTenantName,
    long TotalAmount,
    long PaidAmount,
    long DebtAmount,
    string Status,
    DateTimeOffset CreatedAt);

/// <param name="IsFinal">Hoá đơn cuối lúc trả phòng: chỉ huỷ cùng lần trả phòng.</param>
/// <param name="IsLeaseEnded">Khách đã trả phòng: không huỷ hoá đơn nào của hợp đồng (17.5 quy tắc 15).</param>
/// <param name="PaidAmount">Đã thu và đã trừ cọc.</param>
/// <param name="DepositDeducted">Phần trừ cọc trong <paramref name="PaidAmount"/>.</param>
/// <param name="PreviousDebt">Nợ các tháng trước của hợp đồng, không cộng vào tổng (17.5 quy tắc 13).</param>
/// <param name="LeaseDebt">Tổng còn nợ của hợp đồng: một lần thu không được quá số này (17.5 quy tắc 14).</param>
public sealed record BillDetail(
    long Id,
    long LeaseId,
    string Code,
    string Period,
    long RoomId,
    string RoomCode,
    string MainTenantName,
    bool IsFinal,
    bool IsLeaseEnded,
    IReadOnlyList<BillLineView> Lines,
    long TotalAmount,
    long PaidAmount,
    long DepositDeducted,
    long DebtAmount,
    long PreviousDebt,
    long LeaseDebt,
    string Status,
    DateTimeOffset CreatedAt,
    string CreatedByName,
    string? CancelReason,
    string? CancelledByName,
    DateTimeOffset? CancelledAt);

/// <param name="Kind">RENT, ELECTRICITY, WATER, SERVICE, ADDITION hoặc DEDUCTION; DEDUCTION thì trừ vào tổng.</param>
/// <param name="Unit">DAY, KILOWATT_HOUR, CUBIC_METER, PERSON, VEHICLE hoặc ROOM; null với khoản cộng, trừ.</param>
public sealed record BillLineView(
    string Kind,
    string Description,
    decimal? Quantity,
    string? Unit,
    long? UnitPrice,
    long LineAmount,
    decimal? PreviousReading,
    decimal? CurrentReading,
    decimal? OldMeterFinal,
    decimal? NewMeterStart)
{
    public static BillLineView Of(BillLine line) => new(
        EnumNames.Of(line.Kind),
        line.Description,
        line.Quantity,
        line.Unit is { } unit ? EnumNames.Of(unit) : null,
        line.UnitPrice,
        line.LineAmount,
        line.PreviousReading,
        line.CurrentReading,
        line.OldMeterFinal,
        line.NewMeterStart);
}

/// <summary>Hoá đơn chưa huỷ của một hợp đồng, hiện ở chi tiết phòng (PM03).</summary>
public sealed record LeaseBillView(long Id, string Code, string Period, long TotalAmount, long DebtAmount);

/// <summary>Hoá đơn tính thử của một phòng, chưa ghi (PM08).</summary>
public sealed record BillPreview(long LeaseId, string RoomCode, IReadOnlyList<BillLineView> Lines, long TotalAmount);
