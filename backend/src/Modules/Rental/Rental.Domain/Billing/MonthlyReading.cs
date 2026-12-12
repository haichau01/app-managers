using Rental.Domain.Leasing;

namespace Rental.Domain.Billing;

/// <summary>Lần chốt của kỳ và lần chốt liền trước của cùng hợp đồng (17.5 quy tắc 8).</summary>
public sealed record MonthlyReading(BillingPeriod Period, string RoomCode, MeterReading Previous, MeterReading Current)
{
    public MeterUsage ElectricityUsage() => MeterUsage.OfElectricity(Previous, Current) ?? throw BillingErrors.MeterReadingDecreased(RoomCode, "điện");

    public MeterUsage WaterUsage() => MeterUsage.OfWater(Previous, Current) ?? throw BillingErrors.MeterReadingDecreased(RoomCode, "nước");

    /// <summary>
    /// Lần chốt của <paramref name="period"/> trừ vào lần nào: kỳ gần nhất trước đó của hợp đồng, chưa có thì lần chốt lúc nhận phòng.
    /// Bỏ qua kỳ trước tháng vào: còn sót khi huỷ hoá đơn rồi sửa ngày vào muộn hơn.
    /// </summary>
    public static MeterReading PreviousOf(BillingPeriod period, IReadOnlyCollection<MeterReading> readingsOfLease)
    {
        var moveIn = readingsOfLease.Single(reading => reading.Kind == MeterReadingKind.MoveIn);
        var firstPeriod = BillingPeriod.Of(moveIn.ReadOn).FirstDay;
        return readingsOfLease
            .Where(reading => reading.Period >= firstPeriod && reading.Period < period.FirstDay)
            .MaxBy(reading => reading.Period) ?? moveIn;
    }
}
