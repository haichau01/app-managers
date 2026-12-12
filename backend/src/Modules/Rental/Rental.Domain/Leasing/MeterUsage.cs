namespace Rental.Domain.Leasing;

/// <summary>
/// Tiêu thụ giữa hai lần chốt của một đồng hồ (17.5 quy tắc 8, 9). Thay đồng hồ thì cộng phần của đồng hồ cũ và đồng hồ mới.
/// </summary>
/// <param name="Previous">Null khi lần trước không chốt nước (khu vừa đổi sang tính theo khối): chỉ tính từ số đầu đồng hồ mới.</param>
public sealed record MeterUsage(decimal? Previous, decimal Current, decimal? OldMeterFinal, decimal? NewMeterStart, decimal Quantity)
{
    /// <returns>Null khi số nhỏ hơn số trước nó, hoặc không biết bắt đầu từ số nào.</returns>
    public static MeterUsage? OfElectricity(MeterReading previous, MeterReading current) => Of(
        previous.ElectricityReading, current.ElectricityReading, current.ElectricityOldMeterFinal, current.ElectricityNewMeterStart);

    public static MeterUsage? OfWater(MeterReading previous, MeterReading current) =>
        current.WaterReading is { } reading
            ? Of(previous.WaterReading, reading, current.WaterOldMeterFinal, current.WaterNewMeterStart)
            : null;

    private static MeterUsage? Of(decimal? previous, decimal current, decimal? oldMeterFinal, decimal? newMeterStart)
    {
        var oldMeterUsage = newMeterStart is null || previous is null ? 0 : oldMeterFinal - previous;
        var currentMeterUsage = current - (newMeterStart ?? previous);
        return oldMeterUsage >= 0 && currentMeterUsage >= 0
            ? new MeterUsage(previous, current, oldMeterFinal, newMeterStart, oldMeterUsage.Value + currentMeterUsage.Value)
            : null;
    }
}
