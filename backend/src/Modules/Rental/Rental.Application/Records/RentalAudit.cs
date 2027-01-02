namespace Rental.Application.Records;

/// <summary>Tên việc và tên bảng trong nhật ký phòng trọ (docs/design/glossary.md, "Việc ghi nhật ký").</summary>
internal static class RentalAudit
{
    public const string PropertiesTable = "properties";
    public const string RoomsTable = "rooms";
    public const string ServiceFeesTable = "service_fees";
    public const string UsersTable = "users";
    public const string FundsTable = "funds";
    public const string FundEntriesTable = "fund_entries";
    public const string TenantsTable = "tenants";
    public const string LeasesTable = "leases";
    public const string BillsTable = "bills";
    public const string TrashEntriesTable = "trash_entries";

    public const string CreateProperty = "CREATE_PROPERTY";
    public const string UpdateProperty = "UPDATE_PROPERTY";
    public const string TrashProperty = "TRASH_PROPERTY";
    public const string RestoreProperty = "RESTORE_PROPERTY";

    /// <summary>Chỉ ghi khi xoá hẳn: nạp bản sao lưu dựa vào dòng này để xoá theo (mục 4.11, quy tắc 4).</summary>
    public const string DeleteProperty = "DELETE_PROPERTY";
    public const string StartMaintenance = "START_MAINTENANCE";
    public const string EndMaintenance = "END_MAINTENANCE";
    public const string CreateRoom = "CREATE_ROOM";
    public const string UpdateRoom = "UPDATE_ROOM";
    public const string CreateServiceFee = "CREATE_SERVICE_FEE";
    public const string UpdateServiceFee = "UPDATE_SERVICE_FEE";
    public const string CreateFund = "CREATE_FUND";
    public const string UpdateFund = "UPDATE_FUND";
    public const string CreateFundEntry = "CREATE_FUND_ENTRY";
    public const string CancelFundEntry = "CANCEL_FUND_ENTRY";
    public const string CreateTenant = "CREATE_TENANT";
    public const string UpdateTenant = "UPDATE_TENANT";
    public const string SaveTenantDocument = "SAVE_TENANT_DOCUMENT";
    public const string DeleteTenantDocuments = "DELETE_TENANT_DOCUMENTS";
    public const string RemoveOccupant = "REMOVE_OCCUPANT";
    public const string CreateLease = "CREATE_LEASE";
    public const string UpdateLease = "UPDATE_LEASE";
    public const string CancelLease = "CANCEL_LEASE";
    public const string MoveOut = "MOVE_OUT";
    public const string CancelMoveOut = "CANCEL_MOVE_OUT";
    public const string CreateBill = "CREATE_BILL";
    public const string UpdateBill = "UPDATE_BILL";
    public const string CancelBill = "CANCEL_BILL";
    public const string MoveToTrash = "MOVE_TO_TRASH";
    public const string RestoreFromTrash = "RESTORE_FROM_TRASH";
    public const string PurgeFromTrash = "PURGE_FROM_TRASH";
    public const string CreateUser = "CREATE_USER";
    public const string UpdateUser = "UPDATE_USER";
    public const string LockUser = "LOCK_USER";
    public const string UnlockUser = "UNLOCK_USER";
    public const string ResetPassword = "RESET_PASSWORD";
    public const string AssignProperty = "ASSIGN_PROPERTY";
    public const string UnassignProperty = "UNASSIGN_PROPERTY";
}
