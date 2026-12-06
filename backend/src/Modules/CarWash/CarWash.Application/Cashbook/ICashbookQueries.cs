using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;

namespace CarWash.Application.Cashbook;

/// <summary>Phần đọc của quỹ và hình thức thanh toán. Không theo dõi để sửa.</summary>
public interface ICashbookQueries
{
    /// <summary>Quỹ tiền mặt trước, rồi tài khoản theo id. Không có số dư theo kỳ.</summary>
    Task<IReadOnlyList<FundSummary>> ListFundsAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    /// <summary>
    /// Giao dịch còn hiệu lực từ trước đến <paramref name="periodEnd"/>, gộp tổng tiền theo quỹ, chiều, quỹ bên kia của lần
    /// chuyển quỹ, và trước hay trong kỳ (trước <paramref name="periodStart"/> là trước kỳ).
    /// </summary>
    Task<IReadOnlyList<FundMovement>> ListFundMovementsAsync(
        BusinessLine businessLine,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        CancellationToken cancellationToken);

    /// <summary>Giờ của giao dịch sớm nhất của quỹ, kể cả phiếu đã huỷ; trống nếu chưa có.</summary>
    Task<DateTimeOffset?> FirstEntryTimeAsync(long fundId, CancellationToken cancellationToken);

    /// <summary>Theo thứ tự rồi theo id; kèm hình thức đã dùng để thu tiền chưa.</summary>
    Task<IReadOnlyList<PaymentMethodSummary>> ListPaymentMethodsAsync(CancellationToken cancellationToken);

    Task<bool> PaymentMethodHasPaymentsAsync(long paymentMethodId, CancellationToken cancellationToken);
}
