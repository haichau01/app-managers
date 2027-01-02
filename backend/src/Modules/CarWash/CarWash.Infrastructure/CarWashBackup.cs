using AppManagers.Infrastructure.Backup;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Backup;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Catalog;
using CarWash.Domain.Inventory;
using CarWash.Domain.Receivables;
using CarWash.Domain.Sales;
using CarWash.Domain.Trash;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure;

/// <summary>Phần rửa xe của bản sao lưu (mục 4.11). Thêm bảng thì thêm vào đây; BackupCoverageTests đỏ nếu quên.</summary>
internal static class CarWashBackup
{
    public static readonly BackupModuleData Data = new(
        new BackupModule(
            "car-wash", "rua-xe", "DOWNLOAD_CAR_WASH_BACKUP", "IMPORT_CAR_WASH_BACKUP", "REJECT_CAR_WASH_BACKUP_IMPORT"),
        [
            // Chỉ đơn rửa xe trỏ tới thiết bị
            typeof(Device),
            typeof(CarWashTrashEntry), typeof(CarWashPurgedRow),
            typeof(Category), typeof(Product), typeof(Customer), typeof(Fund), typeof(PaymentMethod), typeof(ExpenseType),
            typeof(Order), typeof(OrderLine), typeof(Payment), typeof(PendingOrder),
            typeof(DebtReceipt), typeof(DebtAllocation),
            typeof(StockDocument), typeof(StockDocumentLine), typeof(StockMovement),
            typeof(FundEntry),
        ],
        [UserRole.Owner, UserRole.Cashier, UserRole.Administrator, UserRole.SuperAdmin],
        // Chỉ mã của khu trọ có dấu gạch, ví dụ KA-PT
        counter => !EF.Functions.Like(counter.Prefix, "%-%"),
        SharedAuditLogPart.ShownInShopSettings)
    {
        DeletableTypes = [typeof(OrderLine)],
        PurgedRowType = typeof(CarWashPurgedRow),
        RecordGroups =
        [
            new BackupRecordGroup("orders", [typeof(Order), typeof(PendingOrder)]),
            new BackupRecordGroup("vouchers", [typeof(FundEntry), typeof(DebtReceipt), typeof(StockDocument)]),
            new BackupRecordGroup("catalog", [typeof(Category), typeof(Product), typeof(Customer)]),
        ],
    };
}
