using CarWash.Application.Common;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using CarWash.Domain.Inventory;

namespace CarWash.Application.Inventory;

/// <summary>Tồn kho M23, lịch sử nhập xuất (F44) và chi tiết phiếu kho: chỉ chủ tiệm vì có giá vốn (Api kiểm tra vai trò).</summary>
public sealed class StockViewService(IInventoryQueries queries)
{
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public Task<StockListPage> ListStockAsync(StockListFilter filter, CancellationToken cancellationToken) =>
        queries.ListStockAsync(CurrentBusinessLine, filter, cancellationToken);

    /// <summary>Hàng đã tắt theo dõi kho vẫn xem được lịch sử cũ.</summary>
    public async Task<StockMovementPage> ListMovementsAsync(long productId, PageRequest page, CancellationToken cancellationToken)
    {
        if (!await queries.ProductExistsAsync(CurrentBusinessLine, productId, cancellationToken))
        {
            throw ProductErrors.NotFound();
        }

        return await queries.ListMovementsAsync(productId, page, cancellationToken);
    }

    public async Task<StockDocumentDetail> GetStockDocumentAsync(long stockDocumentId, CancellationToken cancellationToken) =>
        await queries.FindStockDocumentAsync(stockDocumentId, cancellationToken) ?? throw InventoryErrors.DocumentNotFound();
}
