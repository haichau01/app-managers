using CarWash.Application.Cashbook;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>Chọn quỹ nhận tiền cho từng khoản ở M06 (mục 9.3).</summary>
public sealed class PaymentParts(ReceivingFunds receivingFunds)
{
    public async Task<IReadOnlyList<PaymentPart>> ResolveAsync(IReadOnlyList<PaymentInput> payments, CancellationToken cancellationToken)
    {
        var funds = await receivingFunds.ResolveAsync(
            [.. payments.Select(payment => new ReceivingFundRequest(payment.PaymentMethodId, payment.FundId))],
            cancellationToken);
        return [.. payments.Zip(funds, (payment, fund) => new PaymentPart(fund.PaymentMethodId, fund.PaymentMethodName, fund.FundId, fund.IsCash, payment.Amount))];
    }
}
