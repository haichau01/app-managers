using AppManagers.Shared.Common;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace Rental.Domain.Billing;

/// <summary>Một khoản của hoá đơn phòng: bản chụp đơn giá, chỉ số, cách tính lúc tạo (mục 17.5, 17.9).</summary>
public sealed class BillLine
{
    public const int MaxDescriptionLength = 100;

    private BillLine()
    {
    }

    /// <summary>Quy tắc 5, 6: ở cả kỳ thì đúng giá thuê; vào hoặc ra giữa kỳ thì tính theo ngày, ngày vào và ngày ra đều tính.</summary>
    /// <param name="lastDay">Ngày cuối kỳ, hoặc ngày trả phòng.</param>
    public static BillLine CreateRent(Lease lease, BillingPeriod period, DateOnly lastDay, DateTimeOffset now)
    {
        var firstDay = lease.StartDate > period.FirstDay ? lease.StartDate : period.FirstDay;
        var days = lastDay.DayNumber - firstDay.DayNumber + 1;
        var amount = MoneyRounding.ToWholeDong((decimal)lease.Rent * days / period.DayCount);
        return Create(BillLineKind.Rent, "Tiền phòng", days, BillLineUnit.Day, lease.Rent, amount, now);
    }

    public static BillLine CreateElectricity(MeterUsage usage, long unitPrice, DateTimeOffset now) =>
        CreateMetered(BillLineKind.Electricity, "Điện", usage, BillLineUnit.KilowattHour, unitPrice, now);

    /// <summary>Quy tắc 11: theo khối, theo số người lúc tạo hoá đơn, hoặc khoán mỗi phòng.</summary>
    /// <param name="usage">Chỉ dùng khi tính theo khối.</param>
    public static BillLine CreateWater(Property property, Lease lease, MeterUsage? usage, DateTimeOffset now) => property.WaterPricing switch
    {
        WaterPricing.PerCubicMeter => CreateMetered(
            BillLineKind.Water, "Nước", usage ?? throw LeasingErrors.InvalidMeterReading(), BillLineUnit.CubicMeter, property.WaterPrice, now),
        WaterPricing.PerPerson => CreateCounted(
            BillLineKind.Water, "Nước", lease.OccupantCount, BillLineUnit.Person, property.WaterPrice, now),
        _ => CreateCounted(BillLineKind.Water, "Nước", 1, BillLineUnit.Room, property.WaterPrice, now),
    };

    /// <summary>Quy tắc 7: tính cả tháng, không chia ngày.</summary>
    public static BillLine CreateService(ServiceFee fee, Lease lease, DateTimeOffset now)
    {
        var (count, unit) = fee.Basis switch
        {
            ServiceFeeBasis.PerPerson => (lease.OccupantCount, BillLineUnit.Person),
            ServiceFeeBasis.PerVehicle => (lease.VehicleCount, BillLineUnit.Vehicle),
            _ => (1, BillLineUnit.Room),
        };
        return CreateCounted(BillLineKind.Service, fee.Name, count, unit, fee.UnitPrice, now);
    }

    internal static BillLine CreateAdjustment(BillAdjustment adjustment, DateTimeOffset now) => new()
    {
        Kind = adjustment.Kind,
        Description = adjustment.Description,
        LineAmount = adjustment.Amount,
        CreatedAt = now,
    };

    public long Id { get; private set; }

    public long BillId { get; private set; }

    public BillLineKind Kind { get; private set; }

    public string Description { get; private set; } = null!;

    /// <summary>Số ngày, kWh, m³, người, xe hoặc phòng theo <see cref="Unit"/>; null với khoản cộng, khoản trừ.</summary>
    public decimal? Quantity { get; private set; }

    public BillLineUnit? Unit { get; private set; }

    public long? UnitPrice { get; private set; }

    /// <summary>Luôn không âm, kể cả khoản trừ.</summary>
    public long LineAmount { get; private set; }

    /// <summary>Bốn số dưới chỉ có ở dòng điện, nước tính theo đồng hồ.</summary>
    public decimal? PreviousReading { get; private set; }

    public decimal? CurrentReading { get; private set; }

    public decimal? OldMeterFinal { get; private set; }

    public decimal? NewMeterStart { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public bool IsAdjustment => Kind is BillLineKind.Addition or BillLineKind.Deduction;

    public long SignedAmount => Kind == BillLineKind.Deduction ? -LineAmount : LineAmount;

    private static BillLine CreateMetered(
        BillLineKind kind, string description, MeterUsage usage, BillLineUnit unit, long unitPrice, DateTimeOffset now)
    {
        var line = Create(kind, description, usage.Quantity, unit, unitPrice, MoneyRounding.ToWholeDong(usage.Quantity * unitPrice), now);
        line.PreviousReading = usage.Previous;
        line.CurrentReading = usage.Current;
        line.OldMeterFinal = usage.OldMeterFinal;
        line.NewMeterStart = usage.NewMeterStart;
        return line;
    }

    private static BillLine CreateCounted(
        BillLineKind kind, string description, int count, BillLineUnit unit, long unitPrice, DateTimeOffset now) =>
        Create(kind, description, count, unit, unitPrice, count * unitPrice, now);

    private static BillLine Create(
        BillLineKind kind, string description, decimal quantity, BillLineUnit unit, long unitPrice, long lineAmount, DateTimeOffset now) => new()
    {
        Kind = kind,
        Description = description,
        Quantity = quantity,
        Unit = unit,
        UnitPrice = unitPrice,
        LineAmount = lineAmount,
        CreatedAt = now,
    };
}
