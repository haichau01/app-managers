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
            table.HasCheckConstraint(
                "ck_stock_movements_source_matches_kind",
                "(kind IN ('SALE', 'SALE_CANCELLED') AND order_id IS NOT NULL AND stock_document_id IS NULL)"
                + " OR (kind NOT IN ('SALE', 'SALE_CANCELLED') AND stock_document_id IS NOT NULL AND order_id IS NULL)"));
        builder.IsAppendOnly();

        builder.Property(movement => movement.Quantity).HasPrecision(13, 3);
        builder.Property(movement => movement.UnitCostPrice).HasPrecision(15, 4);
        builder.Property(movement => movement.StockQuantityAfter).HasPrecision(13, 3);
        builder.Property(movement => movement.CostPriceAfter).HasPrecision(15, 4);

        builder.HasOne<Product>().WithMany().HasForeignKey(movement => movement.ProductId);
        builder.HasOne<Order>().WithMany().HasForeignKey(movement => movement.OrderId);
        builder.HasOne<StockDocument>().WithMany().HasForeignKey(movement => movement.StockDocumentId);
    }
}
