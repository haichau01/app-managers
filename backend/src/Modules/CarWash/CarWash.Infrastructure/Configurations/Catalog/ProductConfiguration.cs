using AppManagers.Infrastructure.Trash;
using CarWash.Domain.Catalog;
using CarWash.Domain.Trash;
using CarWash.Infrastructure.Configurations.Common;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Configurations.Catalog;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.IsTrashable<Product, CarWashTrashEntry>();
        builder.ToTable("products", table =>
        {
            // Mục 5.2: giá bán là số nguyên từ 0 đến 999.999.999
            table.HasCheckConstraint("ck_products_sale_price", $"sale_price BETWEEN 0 AND {ProductPricing.MaxSalePrice}");
            // Giá vốn tính ra âm thì giữ giá vốn cũ, nên không bao giờ âm (mục 6.6, quy tắc 7)
            table.HasCheckConstraint("ck_products_cost_price", "cost_price >= 0");
            table.HasCheckConstraint("ck_products_discount_matches_type", DiscountChecks.DiscountMatchesType);
            table.HasCheckConstraint("ck_products_discount_range", DiscountChecks.DiscountValuesInRange);
            // Giảm VNĐ quá giá bán làm giá sau giảm âm (mục 5.2)
            table.HasCheckConstraint(
                "ck_products_discount_within_sale_price",
                "discount_amount IS NULL OR discount_amount <= sale_price");
            // Nhập giá khi bán thì không có giảm giá mặc định (T34)
            table.HasCheckConstraint(
                "ck_products_price_at_sale_without_discount",
                "NOT requires_price_at_sale OR discount_type IS NULL");
            // Tồn được âm (mục 9.3); đang theo dõi kho thì phải biết bật từ lúc nào (mục 6.6)
            table.HasCheckConstraint(
                "ck_products_stock_tracked_since",
                "NOT is_stock_tracked OR stock_tracked_since IS NOT NULL");
        });

        builder.Property(product => product.Code).HasMaxLength(20);
        builder.Property(product => product.Name).HasMaxLength(ProductDetails.MaxNameLength);
        builder.Property(product => product.UnaccentedName).HasMaxLength(ProductDetails.MaxNameLength);
        builder.Property(product => product.DiscountPercent).HasPrecision(5, 2);
        builder.Property(product => product.Unit).HasMaxLength(ProductDetails.MaxUnitLength);
        builder.Property(product => product.ImagePath).HasMaxLength(500);
        builder.Property(product => product.StockQuantity).HasPrecision(13, 3);
        builder.Property(product => product.CostPrice).HasPrecision(15, 4);

        builder.HasOne<Category>().WithMany().HasForeignKey(product => product.CategoryId);
        builder.HasIndex(product => product.Code).IsUnique();
    }
}
