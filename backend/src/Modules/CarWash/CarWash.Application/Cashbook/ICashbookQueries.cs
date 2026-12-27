using CarWash.Application.Common;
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

    /// <summary>
    /// Giao dịch của <paramref name="fundIds"/> trong kỳ, kể cả phiếu đã huỷ, mới nhất trước, theo trang.
    /// <paramref name="scopeFundIds"/> là các quỹ của tab, để biết chuyển quỹ nào nằm trọn trong tab (6.1 quy tắc 17).
    /// </summary>
    Task<FundEntryListPage> ListFundEntriesAsync(
        IReadOnlyCollection<long> scopeFundIds,
        IReadOnlyCollection<long> fundIds,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        FundEntryKind? kind,
        PageRequest page,
        CancellationToken cancellationToken);

    /// <summary>
    /// Giao dịch còn hiệu lực của mọi quỹ trong mảng, trong kỳ, cũ nhất trước: báo cáo quỹ không có phiếu đã huỷ (mục 10.2).
    /// </summary>
    Task<IReadOnlyList<FundEntryListItem>> ListActiveFundEntriesAsync(
        BusinessLine businessLine,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        CancellationToken cancellationToken);

    /// <summary>Một phiếu quỹ của mảng; trống nếu không có.</summary>
    Task<FundEntryDetail?> FindFundEntryAsync(BusinessLine businessLine, long fundEntryId, CancellationToken cancellationToken);

    /// <summary>Theo thứ tự rồi theo id; kèm hình thức đã dùng để thu tiền hay thu nợ chưa.</summary>
    Task<IReadOnlyList<PaymentMethodSummary>> ListPaymentMethodsAsync(CancellationToken cancellationToken);

    /// <summary>Theo id, gồm cả loại đã ngừng dùng.</summary>
    Task<IReadOnlyList<ExpenseTypeSummary>> ListExpenseTypesAsync(CancellationToken cancellationToken);

    Task<bool> PaymentMethodHasPaymentsAsync(long paymentMethodId, CancellationToken cancellationToken);
}
