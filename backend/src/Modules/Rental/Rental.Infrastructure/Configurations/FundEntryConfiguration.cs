using AppManagers.Infrastructure.Trash;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;
using Rental.Domain.Trash;

namespace Rental.Infrastructure.Configurations;

internal sealed class FundEntryConfiguration : IEntityTypeConfiguration<FundEntry>
{
    private const int MaxCodeLength = 20;
    private const int IdempotencyKeyLength = 36;

    // So cột có thể trống phải dùng IS NULL: CHECK cho qua khi biểu thức ra NULL
    internal const string CancellationMatchesStatus =
        "(status = 'CANCELLED' AND cancel_reason IS NOT NULL AND cancelled_by_id IS NOT NULL AND cancelled_at IS NOT NULL)"
        + " OR (status = 'ACTIVE' AND cancel_reason IS NULL AND cancelled_by_id IS NULL AND cancelled_at IS NULL)";

    private const string DirectionMatchesKind =
        "(kind IN ('EXPENSE', 'DEPOSIT_OUT', 'RENT_OUT') AND direction = 'OUT') OR (kind IN ('OTHER_IN', 'DEPOSIT_IN', 'RENT_IN') AND direction = 'IN') OR kind = 'FUND_TRANSFER'";

    private const string LeaseMatchesKind = "(kind IN ('DEPOSIT_IN', 'DEPOSIT_OUT', 'RENT_IN', 'RENT_OUT')) = (lease_id IS NOT NULL)";

    // Dòng thu của lần chuyển quỹ không giữ mã, tìm qua dòng chi; phiếu Trả lại tiền phòng ghi cùng lần trả phòng, tìm qua hợp đồng
    private const string HasIdempotencyKey = "idempotency_key IS NOT NULL OR (kind = 'FUND_TRANSFER' AND direction = 'IN') OR kind = 'RENT_OUT'";

    public void Configure(EntityTypeBuilder<FundEntry> builder)
    {
        builder.IsHiddenInTrash<FundEntry, RentalTrashEntry>();
        builder.ToTable("fund_entries", RentalSchema.Name, table =>
        {
            table.HasCheckConstraint("ck_rental_fund_entries_amount", "amount > 0");
            table.HasCheckConstraint("ck_rental_fund_entries_direction_matches_kind", DirectionMatchesKind);
            table.HasCheckConstraint("ck_rental_fund_entries_lease_matches_kind", LeaseMatchesKind);
            table.HasCheckConstraint("ck_rental_fund_entries_idempotency_key", HasIdempotencyKey);
            table.HasCheckConstraint("ck_rental_fund_entries_counterpart", "counterpart_entry_id IS NULL OR kind = 'FUND_TRANSFER'");
            table.HasCheckConstraint("ck_rental_fund_entries_cancellation", CancellationMatchesStatus);
        });

        builder.Property(entry => entry.Code).HasMaxLength(MaxCodeLength);
        builder.Property(entry => entry.Description).HasMaxLength(FundEntry.MaxDescriptionLength);
        builder.Property(entry => entry.IdempotencyKey).HasMaxLength(IdempotencyKeyLength);
        builder.Property(entry => entry.CancelReason).HasMaxLength(FundEntry.MaxCancelReasonLength);

        builder.HasOne<Fund>().WithMany().HasForeignKey(entry => entry.FundId);
        builder.HasOne<FundEntry>().WithOne().HasForeignKey<FundEntry>(entry => entry.CounterpartEntryId);
        builder.HasOne<Lease>().WithMany().HasForeignKey(entry => entry.LeaseId);
        builder.HasMany(entry => entry.BillAllocations).WithOne().HasForeignKey(allocation => allocation.FundEntryId);
        builder.Navigation(entry => entry.BillAllocations).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne<User>().WithMany().HasForeignKey(entry => entry.CreatedById);
        builder.HasOne<User>().WithMany().HasForeignKey(entry => entry.CancelledById);

        // Chuyển quỹ trong khu: hai dòng chung mã, khác chiều. PT luôn là thu, PC luôn là chi nên chỉ mục này đủ cho mọi phiếu
        builder.HasIndex(entry => new { entry.Code, entry.Direction }).IsUnique();
        builder.HasIndex(entry => entry.IdempotencyKey).IsUnique();

        // Sổ quỹ lọc theo quỹ và ngày, xếp theo giờ (PM12). Dùng thay chỉ mục khoá ngoại fund_id
        builder.HasIndex(entry => new { entry.FundId, entry.OccurredAt });
    }
}
