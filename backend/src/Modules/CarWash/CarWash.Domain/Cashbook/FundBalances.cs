namespace CarWash.Domain.Cashbook;

/// <summary>Số dư ban đầu và ngày bắt đầu của một quỹ, để tính đầu kỳ (6.1 quy tắc 16).</summary>
public sealed record FundOpening(long FundId, FundKind Kind, long OpeningBalance, DateOnly StartDate);

/// <summary>
/// Tổng tiền của các giao dịch quỹ còn hiệu lực, gộp theo quỹ, chiều, quỹ bên kia (chỉ chuyển quỹ có) và trước hay trong kỳ.
/// Phiếu đã huỷ không có ở đây: bị loại ở ngày của phiếu (6.1 quy tắc 18).
/// </summary>
public sealed record FundMovement(long FundId, FundDirection Direction, long? CounterpartFundId, bool IsBeforePeriod, long Amount);

/// <summary>Đầu kỳ, tổng thu, tổng chi, cuối kỳ (6.1 quy tắc 9). Có ngày bắt đầu của một quỹ trong kỳ thì M12 ghi chú (quy tắc 16).</summary>
public sealed record FundBalance(long Opening, long TotalIn, long TotalOut, bool HasStartDateInPeriod)
{
    public long Closing => Opening + TotalIn - TotalOut;
}

/// <summary>Số dư theo kỳ của một quỹ hoặc một nhóm quỹ (M12 ba tab, M13 từng quỹ), theo 6.1 quy tắc 9, 16, 17.</summary>
public sealed class FundBalances(IReadOnlyList<FundOpening> funds, IReadOnlyList<FundMovement> movements, DateOnly from, DateOnly to)
{
    public FundBalance Cash => Of(funds.Where(fund => fund.Kind == FundKind.Cash));

    public FundBalance BankAccounts => Of(funds.Where(fund => fund.Kind == FundKind.BankAccount));

    public FundBalance Total => Of(funds);

    public FundBalance OfFund(long fundId) => Of(funds.Where(fund => fund.FundId == fundId));

    /// <summary>
    /// Chuyển quỹ chỉ tính thu hoặc chi khi quỹ bên kia nằm ngoài nhóm (quy tắc 17): tab Ngân hàng bỏ chuyển giữa hai tài
    /// khoản, Tổng quỹ bỏ mọi lần chuyển. Nhờ vậy đầu kỳ và cuối kỳ của các tab luôn cộng khớp.
    /// </summary>
    private FundBalance Of(IEnumerable<FundOpening> group)
    {
        // Quy tắc 16: kỳ kết thúc trước ngày bắt đầu của quỹ thì quỹ đó tính là 0
        var members = group.Where(fund => fund.StartDate <= to).ToList();
        var memberIds = members.Select(fund => fund.FundId).ToHashSet();
        var counted = movements
            .Where(movement => memberIds.Contains(movement.FundId))
            .Where(movement => movement.CounterpartFundId is not { } counterpart || !memberIds.Contains(counterpart))
            .ToList();

        var opening = members.Sum(fund => fund.OpeningBalance) + counted.Where(movement => movement.IsBeforePeriod).Sum(SignedAmount);
        var inPeriod = counted.Where(movement => !movement.IsBeforePeriod).ToList();
        return new FundBalance(
            opening,
            TotalIn: inPeriod.Where(movement => movement.Direction == FundDirection.In).Sum(movement => movement.Amount),
            TotalOut: inPeriod.Where(movement => movement.Direction == FundDirection.Out).Sum(movement => movement.Amount),
            HasStartDateInPeriod: members.Any(fund => fund.StartDate >= from));
    }

    private static long SignedAmount(FundMovement movement) =>
        movement.Direction == FundDirection.In ? movement.Amount : -movement.Amount;
}
