using CarWash.Domain.Inventory;

namespace CarWash.Application.Inventory;

public interface IStockDocumentRepository
{
    void Add(StockDocument document);

    /// <summary>Kèm các dòng, không theo dõi để sửa.</summary>
    Task<StockDocument?> FindByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken);

    /// <summary>Kèm các dòng, có theo dõi để sửa. Gọi sau khi đã khoá phiếu.</summary>
    Task<StockDocument?> FindForChangeAsync(long stockDocumentId, CancellationToken cancellationToken);

    /// <summary>
    /// Trong các hàng này, hàng đã có tồn ban đầu hoặc phiếu nhập còn hiệu lực từ lần bật theo dõi gần nhất (6.6 quy tắc 8).
    /// Gọi sau khi đã khoá các hàng.
    /// </summary>
    Task<IReadOnlySet<long>> ListProductIdsAlreadyOpenedAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken);
}
