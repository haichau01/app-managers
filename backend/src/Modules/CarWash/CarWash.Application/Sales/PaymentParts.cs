using CarWash.Application.Abstractions;
using CarWash.Application.Cashbook;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>Chọn quỹ nhận tiền cho từng khoản ở M06 theo mục 9.3, chỉ dùng hình thức và tài khoản đang dùng.</summary>
public sealed class PaymentParts(ICarWashRowLocks carWashLocks, IPaymentMethodRepository paymentMethods, IFundRepository funds)
{
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public async Task<IReadOnlyList<PaymentPart>> ResolveAsync(IReadOnlyList<PaymentInput> payments, CancellationToken cancellationToken)
    {
        await carWashLocks.LockPaymentMethodsForUseAsync([.. payments.Select(payment => payment.PaymentMethodId)], cancellationToken);
        var methodsById = (await paymentMethods.ListForChangeAsync(cancellationToken)).ToDictionary(method => method.Id);
        var allFunds = await funds.ListForChangeAsync(CurrentBusinessLine, cancellationToken);
        return [.. payments.Select(payment => Resolve(payment, methodsById, allFunds))];
    }

    private static PaymentPart Resolve(PaymentInput payment, Dictionary<long, PaymentMethod> methodsById, IReadOnlyList<Fund> funds)
    {
        if (!methodsById.TryGetValue(payment.PaymentMethodId, out var method) || !method.IsActive)
        {
            throw SalesErrors.PaymentMethodUnavailable();
        }

        var isCash = method.Kind == PaymentMethodKind.Cash;
        var fundId = isCash ? method.DefaultFundId : BankAccountFor(payment, method, funds);
        var fund = funds.SingleOrDefault(candidate => candidate.Id == fundId);

        // Tiền mặt vào quỹ tiền mặt; chuyển khoản vào tài khoản đang dùng (9.3)
        var fundMatchesKind = fund is not null && fund.IsActive && fund.IsBankAccount != isCash;
        if (!fundMatchesKind)
        {
            throw SalesErrors.PaymentMethodUnavailable();
        }

        return new PaymentPart(method.Id, method.Name, fund!.Id, isCash, payment.Amount);
    }

    // M06: chọn tài khoản; không chọn thì tài khoản của hình thức; không có thì tài khoản mặc định
    private static long BankAccountFor(PaymentInput payment, PaymentMethod method, IReadOnlyList<Fund> funds) =>
        payment.FundId
        ?? method.DefaultFundId
        ?? funds.SingleOrDefault(fund => fund.IsDefault)?.Id
        ?? throw SalesErrors.NoReceivingAccount();
}
