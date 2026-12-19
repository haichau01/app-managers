using AppManagers.Shared.Common;
using CarWash.Application.Cashbook;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>Chọn quỹ nhận tiền cho từng khoản ở M06 (mục 9.3).</summary>
public sealed class PaymentParts(ReceivingFunds receivingFunds)
{
    /// <param name="soldAt">Giờ bán. Trước ngày bắt đầu của quỹ thì từ chối: tiền đó đã nằm trong số dư ban đầu, ghi nữa là cộng hai lần (mục 4.10, quy tắc 5).</param>
    public async Task<IReadOnlyList<PaymentPart>> ResolveAsync(IReadOnlyList<PaymentInput> payments, DateTimeOffset soldAt, CancellationToken cancellationToken)
    {
        var funds = await receivingFunds.ResolveAsync(
            [.. payments.Select(payment => new ReceivingFundRequest(payment.PaymentMethodId, payment.FundId))],
            cancellationToken);
        if (funds.FirstOrDefault(fund => VietnamClock.DateOf(soldAt) < fund.FundStartDate) is { } notStarted)
        {
            throw PendingOrderErrors.SoldBeforeFundStart(notStarted.FundName, notStarted.FundStartDate);
        }

        return [.. payments.Zip(funds, (payment, fund) => new PaymentPart(fund.PaymentMethodId, fund.PaymentMethodName, fund.FundId, fund.IsCash, payment.Amount))];
    }
}
