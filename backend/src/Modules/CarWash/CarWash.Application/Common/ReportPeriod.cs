using AppManagers.Shared.Common;

namespace CarWash.Application.Common;

/// <summary>Khoảng ngày chọn ở M18, chia ngày theo giờ Việt Nam: từ đầu ngày <see cref="From"/> đến trước đầu ngày sau <see cref="To"/>.</summary>
public sealed record ReportPeriod
{
    public const string InvalidDateRangeCode = "INVALID_DATE_RANGE";

    // Ngày quá xa đổi sang giờ UTC thì vượt giới hạn của DateTimeOffset; tiệm chưa có dữ liệu nào trước năm này
    private static readonly DateOnly EarliestDate = new(2000, 1, 1);

    private ReportPeriod(DateOnly from, DateOnly to)
    {
        From = from;
        To = to;
    }

    public DateOnly From { get; }

    public DateOnly To { get; }

    public DateTimeOffset Start => VietnamClock.StartOf(From);

    public DateTimeOffset End => VietnamClock.StartOf(To.AddDays(1));

    /// <summary>M18: từ ngày không sau đến ngày, không chọn ngày tương lai.</summary>
    public static ReportPeriod Create(DateOnly from, DateOnly to, DateOnly today)
    {
        if (from < EarliestDate || from > to || to > today)
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                InvalidDateRangeCode,
                "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc, và không chọn ngày tương lai.");
        }

        return new ReportPeriod(from, to);
    }
}
