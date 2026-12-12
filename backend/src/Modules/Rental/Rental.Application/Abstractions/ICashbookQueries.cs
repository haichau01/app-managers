using Rental.Application.Access;
using Rental.Application.Cashbook;

namespace Rental.Application.Abstractions;

/// <summary>Phần đọc của sổ quỹ khu; không kiểm tra quyền, use case kiểm tra trước bằng <see cref="RentalAccess"/>.</summary>
public interface ICashbookQueries
{
    /// <summary>Quỹ tiền mặt trước, rồi tài khoản đang dùng, rồi tài khoản ngừng dùng; kèm số dư hiện tại.</summary>
    Task<IReadOnlyList<FundView>> ListFundsAsync(long propertyId, CancellationToken cancellationToken);

    /// <summary>Phiếu mới nhất trước.</summary>
    Task<FundEntryPage> ListEntriesAsync(FundEntryQuery query, CancellationToken cancellationToken);

    /// <summary>Kèm tên khu, tên quỹ bên kia; use case bỏ đi với người không được thấy khu khác.</summary>
    Task<FundEntryDetail?> FindEntryAsync(long propertyId, long fundEntryId, CancellationToken cancellationToken);
}
