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

    public long Id { get; private set; }

    public long RoomId { get; private set; }

    public long LeaseId { get; private set; }

    public MeterReadingKind Kind { get; private set; }

    public DateOnly ReadOn { get; private set; }

    /// <summary>kWh.</summary>
    public decimal ElectricityReading { get; private set; }

    /// <summary>m³; null khi khu tính nước theo người hoặc khoán nên không chốt.</summary>
    public decimal? WaterReading { get; private set; }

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

    // Tối đa 1 chữ số lẻ (17.5 quy tắc 8)
    private static decimal RequireReading(decimal value) =>
        value is >= 0 and <= MaxReading && value * 10 % 1 == 0 ? value : throw LeasingErrors.InvalidMeterReading();
}
