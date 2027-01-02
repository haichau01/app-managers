using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rental.Domain.Billing;
using Rental.Domain.Leasing;

namespace Rental.Infrastructure.Configurations;

internal sealed class BillConfiguration : IEntityTypeConfiguration<Bill>
{
    private const int MaxCodeLength = 20;

    public void Configure(EntityTypeBuilder<Bill> builder)
    {
        builder.ToTable("bills", RentalSchema.Name, table =>
        {
            table.HasCheckConstraint("ck_rental_bills_total_amount", "total_amount >= 0");
            table.HasCheckConstraint("ck_rental_bills_deletion", "(deleted_at IS NULL) = (deleted_by_id IS NULL)");
            table.HasCheckConstraint("ck_rental_bills_period", "extract(day FROM period) = 1");
            table.HasCheckConstraint("ck_rental_bills_cancellation", FundEntryConfiguration.CancellationMatchesStatus);
        });

        // PF26: hoá đơn trong Thùng rác không tính ở đâu. Chỗ cần thấy (khôi phục, xoá hẳn khu) dùng IgnoreQueryFilters
        builder.HasQueryFilter(bill => bill.DeletedAt == null);
        builder.Property(bill => bill.Code).HasMaxLength(MaxCodeLength);
        builder.Property(bill => bill.CancelReason).HasMaxLength(Bill.MaxCancelReasonLength);

        builder.HasOne<Lease>().WithMany().HasForeignKey(bill => bill.LeaseId);
        builder.HasOne<MeterReading>().WithMany().HasForeignKey(bill => bill.MeterReadingId);
        builder.HasOne<Bill>().WithOne().HasForeignKey<Bill>(bill => bill.ReplacedBillId);
        builder.HasOne<User>().WithMany().HasForeignKey(bill => bill.CreatedById);
        builder.HasOne<User>().WithMany().HasForeignKey(bill => bill.CancelledById);
        builder.HasOne<User>().WithMany().HasForeignKey(bill => bill.DeletedById);
        builder.HasMany(bill => bill.Lines).WithOne().HasForeignKey(line => line.BillId);
        builder.Navigation(bill => bill.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(bill => bill.Adjustments);

        builder.HasIndex(bill => bill.Code).IsUnique();
        builder.HasIndex(bill => bill.Period);

        // Một hoá đơn chưa huỷ, chưa xoá mỗi hợp đồng mỗi kỳ (17.5 quy tắc 1, 15)
        builder.HasIndex(bill => bill.LeaseId);
        builder.HasIndex(bill => new { bill.LeaseId, bill.Period }, "ux_rental_bills_lease_id_period_active")
            .IsUnique()
            .HasFilter("status = 'ACTIVE' AND deleted_at IS NULL");
    }
}

internal sealed class BillAllocationConfiguration : IEntityTypeConfiguration<BillAllocation>
{
    public void Configure(EntityTypeBuilder<BillAllocation> builder)
    {
        builder.ToTable("bill_allocations", RentalSchema.Name, table =>
        {
            table.HasCheckConstraint("ck_rental_bill_allocations_amount", "amount > 0");
            table.HasCheckConstraint("ck_rental_bill_allocations_source", "(fund_entry_id IS NULL) <> (deposit_deduction_id IS NULL)");
        });

        // Không sửa dòng nào, nhưng không đánh dấu chỉ thêm được: xoá khu thì xoá theo (PF25)
        builder.HasOne<Bill>().WithMany().HasForeignKey(allocation => allocation.BillId);

        builder.HasIndex(allocation => new { allocation.FundEntryId, allocation.BillId }).IsUnique();
        builder.HasIndex(allocation => new { allocation.DepositDeductionId, allocation.BillId }).IsUnique();
    }
}

internal sealed class DepositDeductionConfiguration : IEntityTypeConfiguration<DepositDeduction>
{
    public void Configure(EntityTypeBuilder<DepositDeduction> builder)
    {
        builder.ToTable("deposit_deductions", RentalSchema.Name, table => table.HasCheckConstraint("ck_rental_deposit_deductions_amount", "amount > 0"));

        builder.HasOne<Lease>().WithMany().HasForeignKey(deduction => deduction.LeaseId);
        builder.HasMany(deduction => deduction.BillAllocations).WithOne().HasForeignKey(allocation => allocation.DepositDeductionId);
        builder.Navigation(deduction => deduction.BillAllocations).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Mỗi hợp đồng trả phòng một lần; trả lại sau khi huỷ thì dòng cũ đã huỷ
        builder.HasIndex(deduction => deduction.LeaseId);
        builder.HasIndex(deduction => deduction.LeaseId, "ux_rental_deposit_deductions_lease_id_active").IsUnique().HasFilter("status = 'ACTIVE'");
    }
}

internal sealed class BillLineConfiguration : IEntityTypeConfiguration<BillLine>
{
    // Khoản cộng, trừ thì trống cả ba cột; khoản khác thì đủ cả ba, không được thiếu một
    private const string AdjustmentsHaveNoQuantity =
        "(kind IN ('ADDITION', 'DEDUCTION') AND num_nonnulls(quantity, unit, unit_price) = 0) "
        + "OR (kind NOT IN ('ADDITION', 'DEDUCTION') AND num_nonnulls(quantity, unit, unit_price) = 3)";

    public void Configure(EntityTypeBuilder<BillLine> builder)
    {
        builder.ToTable("bill_lines", RentalSchema.Name, table =>
        {
            table.HasCheckConstraint("ck_rental_bill_lines_line_amount", "line_amount >= 0");
            table.HasCheckConstraint("ck_rental_bill_lines_adjustments_have_no_quantity", AdjustmentsHaveNoQuantity);
        });

        builder.Property(line => line.Description).HasMaxLength(BillLine.MaxDescriptionLength);

        // Thay đồng hồ thì tiêu thụ là tổng của hai đồng hồ, nên rộng hơn chỉ số một chữ số
        builder.Property(line => line.Quantity).HasPrecision(9, 1);
        builder.Property(line => line.PreviousReading).HasPrecision(8, 1);
        builder.Property(line => line.CurrentReading).HasPrecision(8, 1);
        builder.Property(line => line.OldMeterFinal).HasPrecision(8, 1);
        builder.Property(line => line.NewMeterStart).HasPrecision(8, 1);
    }
}
