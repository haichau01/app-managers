using AppManagers.Infrastructure.Persistence;
using CarWash.Domain.Catalog;
using CarWash.Domain.Inventory;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Infrastructure.Configurations.Inventory;

internal sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        // Bán, huỷ bán đến từ đơn; còn lại đến từ phiếu kho. Có đúng một nguồn (mục 9.3)
        builder.ToTable("stock_movements", table =>
        {
            table.HasCheckConstraint(
                "ck_stock_movements_source_matches_kind",
                "(kind IN ('SALE', 'SALE_CANCELLED') AND order_id IS NOT NULL AND stock_document_id IS NULL)"
                + " OR (kind NOT IN ('SALE', 'SALE_CANCELLED') AND stock_document_id IS NOT NULL AND order_id IS NULL)");
            // Dương là vào, âm là ra (mục 9.3). Kiểm kho, tồn ban đầu ghi chênh lệch nên âm hay dương đều được
            table.HasCheckConstraint(
                "ck_stock_movements_quantity_sign_matches_kind",
                "(kind IN ('SALE', 'PURCHASE_CANCELLED') AND quantity < 0)"
                + " OR (kind = 'SALE_CANCELLED' AND quantity > 0)"
                + " OR (kind = 'PURCHASE' AND quantity >= 0)"
                + " OR kind IN ('STOCKTAKE', 'OPENING')");
            // Giá vốn tính ra âm thì giữ giá vốn cũ, nên không bao giờ âm (mục 6.6, quy tắc 7)
            table.HasCheckConstraint("ck_stock_movements_cost_prices", "unit_cost_price >= 0 AND cost_price_after >= 0");
        });
        builder.IsAppendOnly();

        builder.Property(movement => movement.Quantity).HasPrecision(13, 3);
        builder.Property(movement => movement.UnitCostPrice).HasPrecision(15, 4);
        builder.Property(movement => movement.StockQuantityAfter).HasPrecision(13, 3);
        builder.Property(movement => movement.CostPriceAfter).HasPrecision(15, 4);

        // Lịch sử nhập xuất (F44): lọc theo hàng, mới nhất trước, theo trang
        builder.HasIndex(movement => new { movement.ProductId, movement.Id });

        builder.HasOne<Product>().WithMany().HasForeignKey(movement => movement.ProductId);
        // Không khai khoá ngoại: hoá đơn, phiếu kho xoá hẳn sau 30 ngày (F54) mà biến động vẫn giữ, để tồn luôn bằng tổng biến động
        builder.HasIndex(movement => movement.OrderId);
        builder.HasIndex(movement => movement.StockDocumentId);
    }
}
