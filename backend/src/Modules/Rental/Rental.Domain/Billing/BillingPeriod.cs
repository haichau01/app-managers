using System.Globalization;

namespace Rental.Domain.Billing;

/// <summary>Kỳ hoá đơn là một tháng (17.5 quy tắc 1). Cơ sở dữ liệu lưu bằng ngày đầu tháng.</summary>
public sealed record BillingPeriod
{
    private const string Format = "yyyy-MM";

    private BillingPeriod(DateOnly firstDay)
    {
        FirstDay = firstDay;
    }

    public DateOnly FirstDay { get; }

    public DateOnly LastDay => FirstDay.AddMonths(1).AddDays(-1);

    public int DayCount => LastDay.Day;

    public static BillingPeriod Of(DateOnly date) => new(new DateOnly(date.Year, date.Month, 1));

    /// <param name="text">Dạng 2026-12.</param>
    /// <param name="today">Hoá đơn làm cuối kỳ, nên không có kỳ ở tương lai.</param>
    public static BillingPeriod Parse(string? text, DateOnly today) =>
        DateOnly.TryParseExact(text, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var firstDay) && firstDay <= today
            ? new BillingPeriod(firstDay)
            : throw BillingErrors.InvalidPeriod();

    public override string ToString() => FirstDay.ToString(Format, CultureInfo.InvariantCulture);
}
