namespace Rental.Domain.Leasing;

/// <summary>Số nhập cho một đồng hồ khi chốt hằng tháng (PM08).</summary>
/// <param name="OldMeterFinal">Số cuối đồng hồ cũ; chỉ khi thay đồng hồ trong kỳ.</param>
/// <param name="NewMeterStart">Số đầu đồng hồ mới.</param>
public sealed record MeterInput(decimal? Reading, decimal? OldMeterFinal, decimal? NewMeterStart);
