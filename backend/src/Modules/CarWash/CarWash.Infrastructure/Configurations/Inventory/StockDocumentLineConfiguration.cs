using CarWash.Domain.Catalog;
using CarWash.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Infrastructure.Configurations.Inventory;

internal sealed class StockDocumentLineConfiguration : IEntityTypeConfiguration<StockDocumentLine>
{
    public void Configure(EntityTypeBuilder<StockDocumentLine> builder)
    {
        // Số lượng kiểm kho là số thực tế, có thể là 0; tồn sổ bắt buộc khi kiểm kho, tồn ban đầu
        // cần đọc loại phiếu ở bảng khác: kiểm tra ở use case
        builder.ToTable("stock_document_lines", table =>
            table.HasCheckConstraint("ck_stock_document_lines_amounts", "quantity >= 0 AND unit_price >= 0 AND line_amount >= 0"));

        builder.Property(line => line.Quantity).HasPrecision(10, 3);
        builder.Property(line => line.BookQuantity).HasPrecision(13, 3);

        builder.HasOne<StockDocument>().WithMany().HasForeignKey(line => line.StockDocumentId);
        builder.HasOne<Product>().WithMany().HasForeignKey(line => line.ProductId);
    }
}
