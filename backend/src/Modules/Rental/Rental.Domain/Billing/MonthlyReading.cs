using Rental.Domain.Leasing;

namespace Rental.Domain.Billing;

/// <summary>Lần chốt của kỳ và lần chốt liền trước của cùng hợp đồng (17.5 quy tắc 8).</summary>
public sealed record MonthlyReading(BillingPeriod Period, string RoomCode, MeterReading Previous, MeterReading Current)
{
    public MeterUsage ElectricityUsage() => MeterUsage.OfElectricity(Previous, Current) ?? throw BillingErrors.MeterReadingDecreased(RoomCode, "điện");

    public MeterUsage WaterUsage() => MeterUsage.OfWater(Previous, Current) ?? throw BillingErrors.MeterReadingDecreased(RoomCode, "nước");

    /// <summary>
    /// Lần chốt của <paramref name="period"/> trừ vào lần nào: kỳ gần nhất trước đó của hợp đồng, chưa có thì lần chốt lúc nhận phòng.
    /// </summary>
    public static MeterReading PreviousOf(BillingPeriod period, IEnumerable<MeterReading> readingsOfLease) =>
        readingsOfLease.Where(reading => reading.Period is null || reading.Period < period.FirstDay).MaxBy(reading => reading.Period ?? DateOnly.MinValue)
            ?? throw new InvalidOperationException("Hợp đồng nào cũng có lần chốt lúc nhận phòng.");
}
