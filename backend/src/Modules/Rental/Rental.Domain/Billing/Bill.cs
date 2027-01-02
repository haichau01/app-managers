using AppManagers.Shared.Common;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace Rental.Domain.Billing;

/// <summary>
/// Hoá đơn tháng hoặc hoá đơn cuối lúc trả phòng của một hợp đồng (PF04, PF11, mục 17.9, hoa_don_phong). Làm cuối kỳ; đổi giá của khu sau đó không đổi hoá đơn đã tạo
/// (17.5 quy tắc 2, 3).
/// </summary>
public sealed class Bill
{
    public const string CodeSuffix = "HD";
    public const int MaxCancelReasonLength = 200;
    public const int MaxAdjustmentCount = 20;
    public const string ReplacedReason = "Tính lại đến ngày trả phòng, thay bằng hoá đơn cuối";

    /// <summary>Thời gian khôi phục được hoá đơn đã xoá (PF26); quá hạn thì dữ liệu vẫn nằm ở máy chủ.</summary>
    public static readonly TimeSpan TrashRetention = TimeSpan.FromDays(30);

    private readonly List<BillLine> _lines = [];

    private Bill()
    {
    }

    /// <param name="fees">Phí áp dụng cho hợp đồng và khu còn dùng.</param>
    public static Bill CreateMonthly(
        string code, Property property, Lease lease, MonthlyReading reading, IReadOnlyList<ServiceFee> fees, long createdById, DateTimeOffset now) =>
        Create(code, property, lease, reading, fees, createdById, now);

    /// <summary>Hoá đơn cuối: tiền phòng và phí dịch vụ vẫn cả tháng, điện nước đến ngày trả (17.5 quy tắc 6, 7; ví dụ 3).</summary>
    /// <param name="adjustments">Bồi thường và khoản cộng, trừ khác.</param>
    public static Bill CreateFinal(
        string code,
        Property property,
        Lease lease,
        MonthlyReading reading,
        IReadOnlyList<ServiceFee> fees,
        IReadOnlyList<BillAdjustment> adjustments,
        long createdById,
        DateTimeOffset now)
    {
        var bill = Create(code, property, lease, reading, fees, createdById, now);
        bill.SetAdjustments(adjustments, paidAmount: 0, now);
        return bill;
    }

    private static Bill Create(
        string code,
        Property property,
        Lease lease,
        MonthlyReading reading,
        IReadOnlyList<ServiceFee> fees,
        long createdById,
        DateTimeOffset now)
    {
        var bill = new Bill
        {
            Code = code,
            LeaseId = lease.Id,
            Period = reading.Period.FirstDay,
            MeterReadingId = reading.Current.Id,
            Status = BillStatus.Active,
            CreatedById = createdById,
            CreatedAt = now,
        };
        bill._lines.Add(BillLine.CreateRent(lease, reading.Period, now));
        bill._lines.Add(BillLine.CreateElectricity(reading.ElectricityUsage(), property.ElectricityPrice, now));
        bill._lines.Add(BillLine.CreateWater(
            property, lease, property.WaterPricing == WaterPricing.PerCubicMeter ? reading.WaterUsage() : null, now));

        // Không có xe thì không ghi dòng giữ xe 0đ
        bill._lines.AddRange(fees.Select(fee => BillLine.CreateService(fee, lease, now)).Where(line => line.Quantity > 0));
        bill.UpdateTotal(now);
        return bill;
    }

    public long Id { get; private set; }

    public string Code { get; private set; } = null!;

    public long LeaseId { get; private set; }

    /// <summary>Ngày đầu của tháng.</summary>
    public DateOnly Period { get; private set; }

    public long MeterReadingId { get; private set; }

    /// <summary>
    /// Hoá đơn tháng mà hoá đơn cuối này thay thế; tiền đã thu của hoá đơn đó tính vào hoá đơn này (17.5 quy tắc 17a). Null khi tháng trả phòng
    /// chưa có hoá đơn, hoặc lần trả phòng đã huỷ.
    /// </summary>
    public long? ReplacedBillId { get; private set; }

    public long TotalAmount { get; private set; }

    public BillStatus Status { get; private set; }

    public string? CancelReason { get; private set; }

    public long? CancelledById { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    /// <summary>Lúc vào Thùng rác (PF26); trống là chưa xoá. Trạng thái giữ nguyên để khôi phục đúng như cũ.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    public long? DeletedById { get; private set; }

    public long CreatedById { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyList<BillLine> Lines => _lines;

    public IReadOnlyList<BillLine> Adjustments => [.. _lines.Where(line => line.IsAdjustment)];

    /// <summary>Đặt lại toàn bộ khoản cộng, khoản trừ; gửi lại cùng danh sách thì kết quả như cũ.</summary>
    /// <param name="paidAmount">Đã thu và đã trừ cọc: tổng mới không được thấp hơn.</param>
    public void SetAdjustments(IReadOnlyList<BillAdjustment> adjustments, long paidAmount, DateTimeOffset now)
    {
        EnsureActive();
        if (adjustments.Count > MaxAdjustmentCount)
        {
            throw BillingErrors.InvalidAdjustment();
        }

        _lines.RemoveAll(line => line.IsAdjustment);
        _lines.AddRange(adjustments.Select(adjustment => BillLine.CreateAdjustment(adjustment, now)));
        UpdateTotal(now);
        if (TotalAmount < paidAmount)
        {
            throw BillingErrors.TotalBelowPaid();
        }
    }

    /// <summary>Giữ lại để tra cứu; kỳ này tạo lại hoá đơn được. Đã thu đồng nào thì phải huỷ phiếu thu trước (17.5 quy tắc 15).</summary>
    public void Cancel(long cancelledById, string? reason, long paidAmount, DateTimeOffset now)
    {
        EnsureActive();
        if (paidAmount > 0)
        {
            throw BillingErrors.BillHasPayments();
        }

        SetCancelled(cancelledById, NameRules.RequireName(reason ?? "", MaxCancelReasonLength, "Lý do huỷ"), now);
    }

    /// <summary>
    /// Trả phòng trong tháng đã có hoá đơn: huỷ để làm hoá đơn cuối thay thế, kể cả khi đã thu tiền. Phải lưu trước khi thêm hoá đơn cuối, vì
    /// mỗi kỳ chỉ một hoá đơn chưa huỷ.
    /// </summary>
    public void CancelForFinalBill(long cancelledById, DateTimeOffset now)
    {
        EnsureActive();
        SetCancelled(cancelledById, ReplacedReason, now);
    }

    /// <summary>Hoá đơn cuối nhận phần đã thu của hoá đơn tháng.</summary>
    public void Replace(Bill monthlyBill) => ReplacedBillId = monthlyBill.Id;

    /// <summary>Huỷ trả phòng: phần đã thu trở về hoá đơn tháng.</summary>
    public void ReleaseReplacedBill(DateTimeOffset now)
    {
        ReplacedBillId = null;
        UpdatedAt = now;
    }

    /// <summary>Huỷ trả phòng: hoá đơn tháng có lại hiệu lực với đúng các khoản cũ (17.5 quy tắc 22).</summary>
    public void Restore(DateTimeOffset now)
    {
        Status = BillStatus.Active;
        CancelReason = null;
        CancelledById = null;
        CancelledAt = null;
        UpdatedAt = now;
    }

    /// <summary>Không còn tính ở đâu (PF26); phiếu thu của hoá đơn do use case chuyển cùng lúc.</summary>
    public void MoveToTrash(long deletedById, DateTimeOffset now)
    {
        DeletedById = deletedById;
        DeletedAt = now;
        UpdatedAt = now;
    }

    public void RestoreFromTrash(DateTimeOffset now)
    {
        if (DeletedAt + TrashRetention <= now)
        {
            throw BillingErrors.TrashExpired();
        }

        DeletedById = null;
        DeletedAt = null;
        UpdatedAt = now;
    }

    private void SetCancelled(long cancelledById, string reason, DateTimeOffset now)
    {
        CancelReason = reason;
        Status = BillStatus.Cancelled;
        CancelledById = cancelledById;
        CancelledAt = now;
        UpdatedAt = now;
    }

    private void EnsureActive()
    {
        if (Status == BillStatus.Cancelled)
        {
            throw BillingErrors.AlreadyCancelled();
        }
    }

    private void UpdateTotal(DateTimeOffset now)
    {
        var total = _lines.Sum(line => line.SignedAmount);
        if (total < 0)
        {
            throw BillingErrors.NegativeTotal();
        }

        TotalAmount = total;
        UpdatedAt = now;
    }
}
