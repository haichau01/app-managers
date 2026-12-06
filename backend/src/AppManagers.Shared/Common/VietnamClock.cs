namespace AppManagers.Shared.Common;

/// <summary>
/// Chia ngày theo giờ Việt Nam: ngày từ 00:00 đến 23:59 giờ Việt Nam (mục 1, bảng thuật ngữ; mục 16).
/// Giờ lưu trong cơ sở dữ liệu luôn là UTC; lớp này chỉ đổi qua lại khi cần biết "ngày nào".
/// </summary>
public static class VietnamClock
{
    private const string TimeZoneId = "Asia/Ho_Chi_Minh";

    // Tên IANA đọc được cả trên Linux (tzdata trong image) và Windows (.NET tự đổi tên qua ICU)
    private static readonly TimeZoneInfo VietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    /// <summary>Ngày theo giờ Việt Nam của một thời điểm. Thanh toán lúc 00:00 trở đi là ngày mới (mục 15, trường hợp 13).</summary>
    public static DateOnly DateOf(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, VietnamTimeZone).DateTime);

    /// <summary>Giờ Việt Nam của một thời điểm, để ghi lên file xuất và bản in (mục 10.1).</summary>
    public static DateTime LocalTimeOf(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, VietnamTimeZone).DateTime;

    /// <summary>
    /// Thời điểm 00:00 giờ Việt Nam của ngày, theo UTC. Lọc một ngày là từ đầu ngày đó đến trước đầu ngày sau.
    /// </summary>
    public static DateTimeOffset StartOf(DateOnly date)
    {
        var localMidnight = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var offset = VietnamTimeZone.GetUtcOffset(localMidnight);
        return new DateTimeOffset(localMidnight, offset).ToUniversalTime();
    }
}
