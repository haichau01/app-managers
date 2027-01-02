using CarWash.Domain.Cashbook;

namespace CarWash.Application.Cashbook;

/// <summary>Ghi phiếu quỹ trong cùng transaction với hoá đơn (docs/code-conventions.md, "Ghi dữ liệu"); nạp phiếu tay để huỷ.</summary>
public interface IFundEntryRepository
{
    void Add(FundEntry entry);

    /// <summary>Phiếu đã ghi bằng mã chống trùng này: một dòng, hoặc hai dòng nếu là chuyển quỹ. Gọi sau khi khoá mã.</summary>
    Task<IReadOnlyList<FundEntry>> ListByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken);

    /// <summary>Id các dòng của cùng một phiếu: hai đầu nếu là chuyển quỹ, không thì chính dòng đó; trống nếu không có.</summary>
    Task<IReadOnlyList<long>> ListDocumentEntryIdsAsync(long fundEntryId, CancellationToken cancellationToken);

    /// <summary>Nạp để sửa, xếp theo id. Gọi sau khi khoá các dòng.</summary>
    /// <summary>Id phiếu thu quỹ của một phiếu thu nợ; trống nếu không có.</summary>
    Task<long?> FindIdByDebtReceiptAsync(long debtReceiptId, CancellationToken cancellationToken);

    /// <summary>Phiếu chi tiền hàng của một phiếu nhập; trống nếu phiếu nhập không trả từ quỹ.</summary>
    Task<long?> FindIdByStockDocumentAsync(long stockDocumentId, CancellationToken cancellationToken);

    Task<IReadOnlyList<FundEntry>> ListForChangeAsync(IReadOnlyCollection<long> fundEntryIds, CancellationToken cancellationToken);
}
