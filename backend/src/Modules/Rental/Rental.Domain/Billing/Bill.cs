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

    private readonly List<BillLine> _lines = [];

    private Bill()
    {
    }

    /// <param name="fees">Phí áp dụng cho hợp đồng và khu còn dùng.</param>
    public static Bill CreateMonthly(
        string code, Property property, Lease lease, MonthlyReading reading, IReadOnlyList<ServiceFee> fees, long createdById, DateTimeOffset now) =>
        Create(code, property, lease, reading, reading.Period.LastDay, fees, createdById, now);

    /// <summary>Hoá đơn cuối: tiền phòng tính đến hết ngày trả, phí dịch vụ vẫn cả tháng (17.5 quy tắc 6, 7; ví dụ 3).</summary>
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
        var bill = Create(code, property, lease, reading, reading.Current.ReadOn, fees, createdById, now);
        bill.SetAdjustments(adjustments, paidAmount: 0, now);
        return bill;
    }

    private static Bill Create(
        string code,
        Property property,
        Lease lease,
        MonthlyReading reading,
        DateOnly lastDay,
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
        bill._lines.Add(BillLine.CreateRent(lease, reading.Period, lastDay, now));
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

    public long TotalAmount { get; private set; }

    public BillStatus Status { get; private set; }

    public string? CancelReason { get; private set; }

    public long? CancelledById { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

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

        CancelReason = NameRules.RequireName(reason ?? "", MaxCancelReasonLength, "Lý do huỷ");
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
