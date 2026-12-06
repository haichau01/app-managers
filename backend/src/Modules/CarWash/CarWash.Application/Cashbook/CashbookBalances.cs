using CarWash.Domain.Cashbook;

namespace CarWash.Application.Cashbook;

/// <summary>Đầu kỳ, tổng thu, tổng chi, cuối kỳ (6.1 quy tắc 9). Có ngày bắt đầu của một quỹ trong kỳ thì M12 ghi chú (quy tắc 16).</summary>
public sealed record BalanceSummary(long Opening, long TotalIn, long TotalOut, long Closing, bool HasStartDateInPeriod)
{
    internal static BalanceSummary From(FundBalance balance) =>
        new(balance.Opening, balance.TotalIn, balance.TotalOut, balance.Closing, balance.HasStartDateInPeriod);
}

/// <summary>Một quỹ kèm số dư trong kỳ (M13).</summary>
public sealed record FundBalanceSummary(FundSummary Fund, BalanceSummary Balance);

/// <summary>Số dư theo kỳ cho M12 ba tab và M13 từng quỹ; chỉ chủ tiệm (bảng 2.2).</summary>
public sealed record CashbookBalances(
    DateOnly From,
    DateOnly To,
    BalanceSummary Cash,
    BalanceSummary BankAccounts,
    BalanceSummary Total,
    IReadOnlyList<FundBalanceSummary> Funds);
