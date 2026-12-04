using CarWash.Domain.Catalog;
using CarWash.Domain.Sales;
using CarWash.Infrastructure.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarWash.Infrastructure.Configurations.Sales;

internal sealed class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.ToTable("order_lines", table =>
        {
            table.HasCheckConstraint("ck_order_lines_quantity", "quantity > 0");
            // Giá mới là giá chuẩn để tính: 0 ≤ giá mới ≤ đơn giá (mục 9.3)
            table.HasCheckConstraint("ck_order_lines_discounted_price", "unit_price >= 0 AND discounted_price BETWEEN 0 AND unit_price");
            // Nhập theo giá mới thì không có số tiền hay phần trăm giảm
            table.HasCheckConstraint("ck_order_lines_discount_matches_type", DiscountChecks.DiscountMatchesType);
            table.HasCheckConstraint("ck_order_lines_discount_range", DiscountChecks.DiscountValuesInRange);
            table.HasCheckConstraint(
                "ck_order_lines_amounts",
                "list_amount >= 0 AND line_amount >= 0 AND allocated_order_discount >= 0 AND net_revenue >= 0 AND cost_amount >= 0");
            // Không giảm thì giá mới bằng đơn giá; giá vốn không âm (mục 6.6, quy tắc 7)
            table.HasCheckConstraint("ck_order_lines_no_discount_keeps_price", "discount_type IS NOT NULL OR discounted_price = unit_price");
            table.HasCheckConstraint("ck_order_lines_unit_cost_price", "unit_cost_price >= 0");
        });

        builder.Property(line => line.CategoryName).HasMaxLength(50);
        builder.Property(line => line.ParentCategoryName).HasMaxLength(50);
        builder.Property(line => line.ProductCode).HasMaxLength(20);
        builder.Property(line => line.ProductName).HasMaxLength(100);
        builder.Property(line => line.Unit).HasMaxLength(20);
        builder.Property(line => line.Quantity).HasPrecision(10, 3);
        builder.Property(line => line.DiscountPercent).HasPrecision(5, 2);
        builder.Property(line => line.UnitCostPrice).HasPrecision(15, 4);
        builder.Property(line => line.Note).HasMaxLength(200);

        builder.HasOne<Order>().WithMany().HasForeignKey(line => line.OrderId);
        builder.HasOne<Product>().WithMany().HasForeignKey(line => line.ProductId);
        builder.HasOne<Category>().WithMany().HasForeignKey(line => line.CategoryId);
        builder.HasOne<Category>().WithMany().HasForeignKey(line => line.ParentCategoryId);
    }
}
