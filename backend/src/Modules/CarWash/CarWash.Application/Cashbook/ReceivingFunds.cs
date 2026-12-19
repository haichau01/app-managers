using CarWash.Application.Abstractions;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;

namespace CarWash.Application.Cashbook;

/// <summary>Hình thức người dùng chọn và tài khoản chọn thêm (chuyển khoản), trống thì theo hình thức.</summary>
public sealed record ReceivingFundRequest(long PaymentMethodId, long? FundId);

/// <summary>Quỹ nhận tiền đã chọn cho một khoản, kèm tên hình thức lúc thu.</summary>
public sealed record ReceivingFund(long PaymentMethodId, string PaymentMethodName, long FundId, bool IsCash, string FundName, DateOnly FundStartDate);

/// <summary>
/// Chọn quỹ nhận tiền theo mục 9.3, chỉ dùng hình thức và tài khoản đang dùng. Dùng chung cho thanh toán (M06) và thu nợ (M22).
/// </summary>
public sealed class ReceivingFunds(ICarWashRowLocks carWashLocks, IPaymentMethodRepository paymentMethods, IFundRepository funds)
{
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    /// <returns>Quỹ theo đúng thứ tự của <paramref name="requests"/>.</returns>
    public async Task<IReadOnlyList<ReceivingFund>> ResolveAsync(IReadOnlyList<ReceivingFundRequest> requests, CancellationToken cancellationToken)
    {
        await carWashLocks.LockPaymentMethodsForUseAsync([.. requests.Select(request => request.PaymentMethodId)], cancellationToken);
        var methodsById = (await paymentMethods.ListForChangeAsync(cancellationToken)).ToDictionary(method => method.Id);
        var allFunds = await funds.ListForChangeAsync(CurrentBusinessLine, cancellationToken);
        return [.. requests.Select(request => Resolve(request, methodsById, allFunds))];
    }

    private static ReceivingFund Resolve(ReceivingFundRequest request, Dictionary<long, PaymentMethod> methodsById, IReadOnlyList<Fund> funds)
    {
        if (!methodsById.TryGetValue(request.PaymentMethodId, out var method) || !method.IsActive)
        {
            throw CashbookErrors.PaymentMethodUnavailable();
        }

        var isCash = method.Kind == PaymentMethodKind.Cash;
        var fundId = isCash ? method.DefaultFundId : BankAccountFor(request, method, funds);
        var fund = funds.SingleOrDefault(candidate => candidate.Id == fundId);

        // Tiền mặt vào quỹ tiền mặt; chuyển khoản vào tài khoản đang dùng (9.3)
        var fundMatchesKind = fund is not null && fund.IsActive && fund.IsBankAccount != isCash;
        if (!fundMatchesKind)
        {
            throw CashbookErrors.PaymentMethodUnavailable();
        }

        return new ReceivingFund(method.Id, method.Name, fund!.Id, isCash, fund.Name, fund.StartDate);
    }

    // M06, M22: chọn tài khoản; không chọn thì tài khoản của hình thức; không có thì tài khoản mặc định
    private static long BankAccountFor(ReceivingFundRequest request, PaymentMethod method, IReadOnlyList<Fund> funds) =>
        request.FundId
        ?? method.DefaultFundId
        ?? funds.SingleOrDefault(fund => fund.IsDefault)?.Id
        ?? throw CashbookErrors.NoReceivingAccount();
}
