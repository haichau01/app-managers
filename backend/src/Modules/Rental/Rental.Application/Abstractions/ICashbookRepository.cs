using Rental.Domain.Cashbook;

namespace Rental.Application.Abstractions;

/// <summary>Nạp để ghi quỹ và phiếu quỹ của khu; gọi sau khi đã khoá khu. Phần đọc ở <see cref="ICashbookQueries"/>.</summary>
public interface ICashbookRepository
{
    /// <summary>Quỹ của đúng khu này; quỹ của khu khác thì như không có.</summary>
    Task<Fund?> FindFundAsync(long propertyId, long fundId, CancellationToken cancellationToken);

    /// <summary>Giờ của giao dịch đầu tiên, tính cả phiếu đã huỷ.</summary>
    Task<DateTimeOffset?> FindFirstEntryTimeAsync(long fundId, CancellationToken cancellationToken);

    /// <summary>Phiếu của đúng khu này, và đầu kia nếu là chuyển quỹ. Danh sách trống khi khu không có phiếu.</summary>
    Task<IReadOnlyList<FundEntry>> ListDocumentAsync(long propertyId, long fundEntryId, CancellationToken cancellationToken);

    Task<FundEntry?> FindByIdempotencyKeyAsync(long propertyId, string idempotencyKey, CancellationToken cancellationToken);

    /// <summary>Các phiếu chưa huỷ thuộc một loại của hợp đồng.</summary>
    Task<IReadOnlyList<FundEntry>> ListActiveEntriesOfLeaseAsync(long leaseId, FundEntryKind kind, CancellationToken cancellationToken);

    void Add(Fund fund);

    void Add(FundEntry entry);
}
