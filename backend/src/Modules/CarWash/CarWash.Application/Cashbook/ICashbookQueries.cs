using CarWash.Domain.Common;

namespace CarWash.Application.Cashbook;

/// <summary>Phần đọc của quỹ và hình thức thanh toán. Không theo dõi để sửa.</summary>
public interface ICashbookQueries
{
    /// <summary>Quỹ tiền mặt trước, rồi tài khoản theo id. Không có số dư (giai đoạn 2).</summary>
    Task<IReadOnlyList<FundSummary>> ListFundsAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    /// <summary>Theo thứ tự rồi theo id; kèm hình thức đã dùng để thu tiền chưa.</summary>
    Task<IReadOnlyList<PaymentMethodSummary>> ListPaymentMethodsAsync(CancellationToken cancellationToken);

    Task<bool> PaymentMethodHasPaymentsAsync(long paymentMethodId, CancellationToken cancellationToken);
}
