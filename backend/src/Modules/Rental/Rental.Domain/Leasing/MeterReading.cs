using Rental.Domain.Properties;

namespace Rental.Domain.Leasing;

/// <summary>Một lần chốt chỉ số điện, nước của một hợp đồng (mục 17.9, chi_so).</summary>
public sealed class MeterReading
{
    public const decimal MaxReading = 9_999_999.9m;

    private MeterReading()
    {
    }

    public static MeterReading CreateMoveIn(Lease lease, WaterPricing waterPricing, decimal? electricity, decimal? water, DateTimeOffset now)
    {
        var reading = new MeterReading { RoomId = lease.RoomId, LeaseId = lease.Id, Kind = MeterReadingKind.MoveIn, CreatedAt = now };
        reading.CorrectMoveIn(lease, waterPricing, electricity, water, now);
        return reading;
    }

    /// <param name="readOn">Ngày chốt, nằm trong kỳ.</param>
    public static MeterReading CreatePeriodic(
        Lease lease, DateOnly period, DateOnly readOn, WaterPricing waterPricing, MeterInput electricity, MeterInput water, DateTimeOffset now)
    {
        var reading = new MeterReading
        {
            RoomId = lease.RoomId,
            LeaseId = lease.Id,
            Kind = MeterReadingKind.Periodic,
            Period = period,
            CreatedAt = now,
        };
        reading.CorrectPeriodic(readOn, waterPricing, electricity, water, now);
        return reading;
    }

    /// <summary>Chốt vào ngày trả phòng. Huỷ trả phòng thì giữ lại để tra cứu, đi theo hoá đơn cuối đã huỷ.</summary>
    public static MeterReading CreateMoveOut(
        Lease lease, DateOnly moveOutDate, WaterPricing waterPricing, MeterInput electricity, MeterInput water, DateTimeOffset now)
    {
        var reading = new MeterReading { RoomId = lease.RoomId, LeaseId = lease.Id, Kind = MeterReadingKind.MoveOut, CreatedAt = now };
        reading.SetNumbers(moveOutDate, waterPricing, electricity, water, now);
        return reading;
    }

    public long Id { get; private set; }

    public long RoomId { get; private set; }

    public long LeaseId { get; private set; }

    public MeterReadingKind Kind { get; private set; }

    /// <summary>Ngày đầu tháng của kỳ; null với lần chốt lúc nhận phòng, trả phòng.</summary>
    public DateOnly? Period { get; private set; }

    public DateOnly ReadOn { get; private set; }

    /// <summary>kWh.</summary>
    public decimal ElectricityReading { get; private set; }

    /// <summary>m³; null khi khu tính nước theo người hoặc khoán nên không chốt.</summary>
    public decimal? WaterReading { get; private set; }

    /// <summary>Bốn số thay đồng hồ giữa kỳ (PF20); null khi không thay.</summary>
    public decimal? ElectricityOldMeterFinal { get; private set; }

    public decimal? ElectricityNewMeterStart { get; private set; }

    public decimal? WaterOldMeterFinal { get; private set; }

    public decimal? WaterNewMeterStart { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Ngày chốt là ngày vào của hợp đồng.</summary>
    public void CorrectMoveIn(Lease lease, WaterPricing waterPricing, decimal? electricity, decimal? water, DateTimeOffset now)
    {
        if (electricity is null || (water is null && waterPricing == WaterPricing.PerCubicMeter))
        {
            throw LeasingErrors.InvalidMeterReading();
        }

        ElectricityReading = RequireReading(electricity.Value);
        WaterReading = water is { } value ? RequireReading(value) : null;
        ReadOn = lease.StartDate;
        UpdatedAt = now;
    }

    public void CorrectPeriodic(DateOnly readOn, WaterPricing waterPricing, MeterInput electricity, MeterInput water, DateTimeOffset now) =>
        SetNumbers(readOn, waterPricing, electricity, water, now);

    public bool HasSameNumbers(WaterPricing waterPricing, MeterInput electricity, MeterInput water) =>
        electricity == new MeterInput(ElectricityReading, ElectricityOldMeterFinal, ElectricityNewMeterStart)
        && (waterPricing == WaterPricing.PerCubicMeter ? water : new MeterInput(null, null, null))
            == new MeterInput(WaterReading, WaterOldMeterFinal, WaterNewMeterStart);

    // Nước chỉ chốt khi khu tính theo khối. Số mới nhỏ hơn số cũ thì MeterUsage báo, vì cần lần chốt trước
    private void SetNumbers(DateOnly readOn, WaterPricing waterPricing, MeterInput electricity, MeterInput water, DateTimeOffset now)
    {
        var countedWater = waterPricing == WaterPricing.PerCubicMeter ? water : null;
        ElectricityReading = RequireReading(electricity.Reading ?? throw LeasingErrors.InvalidMeterReading());
        ElectricityOldMeterFinal = OptionalReading(electricity.OldMeterFinal);
        ElectricityNewMeterStart = OptionalReading(electricity.NewMeterStart);
        WaterReading = countedWater is null ? null : RequireReading(countedWater.Reading ?? throw LeasingErrors.InvalidMeterReading());
        WaterOldMeterFinal = OptionalReading(countedWater?.OldMeterFinal);
        WaterNewMeterStart = OptionalReading(countedWater?.NewMeterStart);
        if (IsHalfReplaced(ElectricityOldMeterFinal, ElectricityNewMeterStart) || IsHalfReplaced(WaterOldMeterFinal, WaterNewMeterStart))
        {
            throw LeasingErrors.InvalidMeterReading();
        }

        ReadOn = readOn;
        UpdatedAt = now;
    }

    // Có số cuối đồng hồ cũ thì phải có số đầu đồng hồ mới. Chiều ngược lại hợp lệ khi lần trước không chốt nước
    private static bool IsHalfReplaced(decimal? oldMeterFinal, decimal? newMeterStart) => oldMeterFinal is not null && newMeterStart is null;

    private static decimal? OptionalReading(decimal? value) => value is { } reading ? RequireReading(reading) : null;

    // Tối đa 1 chữ số lẻ (17.5 quy tắc 8)
    private static decimal RequireReading(decimal value) =>
        value is >= 0 and <= MaxReading && value * 10 % 1 == 0 ? value : throw LeasingErrors.InvalidMeterReading();
}
