using AppManagers.Infrastructure.Backup;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Backup;
using Microsoft.EntityFrameworkCore;
using Rental.Domain.Access;
using Rental.Domain.Billing;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;
using Rental.Domain.Records;
using Rental.Domain.Trash;

namespace Rental.Infrastructure;

/// <summary>Phần nhà trọ của bản sao lưu (mục 4.11). Thêm bảng thì thêm vào đây; BackupCoverageTests đỏ nếu quên.</summary>
internal static class RentalBackup
{
    public static readonly BackupModuleData Data = new(
        new BackupModule("rental", "nha-tro", "DOWNLOAD_RENTAL_BACKUP", "IMPORT_RENTAL_BACKUP", "REJECT_RENTAL_BACKUP_IMPORT"),
        [
            typeof(Property), typeof(RentalTrashEntry), typeof(RentalPurgedRow), typeof(PropertyManager), typeof(Room), typeof(ServiceFee),
            typeof(Tenant), typeof(TenantDocument), typeof(Lease), typeof(LeaseOccupant), typeof(LeaseServiceFee), typeof(MeterReading),
            typeof(Fund), typeof(FundEntry), typeof(Bill), typeof(BillLine), typeof(BillAllocation), typeof(DepositDeduction),
            typeof(RentalAuditLog),
        ],
        [UserRole.PropertyManager, UserRole.Administrator, UserRole.SuperAdmin],
        // Mã của khu trọ có dấu gạch, ví dụ KA-PT
        counter => EF.Functions.Like(counter.Prefix, "%-%"),
        SharedAuditLogPart.LeftOutOfShopSettings)
    {
        DeletableTypes =
        [
            typeof(PropertyManager), typeof(TenantDocument), typeof(LeaseOccupant), typeof(LeaseServiceFee), typeof(BillLine),
        ],
        PurgedRowType = typeof(RentalPurgedRow),
        DeletableOwner = new BackupDeletableOwner(typeof(Property), "DELETE_PROPERTY"),
        RecordGroups =
        [
            new BackupRecordGroup("leases", [typeof(Lease)]),
            new BackupRecordGroup("bills", [typeof(Bill)]),
            new BackupRecordGroup("vouchers", [typeof(FundEntry)]),
            new BackupRecordGroup("tenants", [typeof(Tenant), typeof(Room)]),
        ],
        OwnAuditLogType = typeof(RentalAuditLog),
    };
}
