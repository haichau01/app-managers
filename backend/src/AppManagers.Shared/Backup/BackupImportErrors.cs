using AppManagers.Shared.Common;

namespace AppManagers.Shared.Backup;

/// <summary>Các lý do không nạp được bản sao lưu (mục 4.11, NT29).</summary>
public static class BackupImportErrors
{
    public const string FileUnreadableCode = "BACKUP_FILE_UNREADABLE";
    public const string ModuleNotInFileCode = "BACKUP_MODULE_NOT_IN_FILE";
    public const string SchemaMismatchCode = "BACKUP_SCHEMA_MISMATCH";
    public const string ModuleNotEmptyCode = "BACKUP_MODULE_NOT_EMPTY";
    public const string ShopMismatchCode = "BACKUP_SHOP_MISMATCH";
    public const string AccountsMismatchCode = "BACKUP_ACCOUNTS_MISMATCH";
    public const string TestDataResetCode = "BACKUP_BEFORE_TEST_DATA_RESET";
    public const string NotNewerCode = "BACKUP_NOT_NEWER";
    public const string WrongShopNameCode = "BACKUP_SHOP_NAME_WRONG";
    public const string SystemBusyCode = "BACKUP_SYSTEM_BUSY";

    /// <summary>Yêu cầu ghi từ máy khác trong lúc đang nạp; trả kèm HTTP 503 để máy đó tự gửi lại sau.</summary>
    public const string ImportRunningCode = "BACKUP_IMPORT_RUNNING";

    public static BusinessRuleException FileUnreadable() =>
        new(BusinessRuleKind.Invalid, FileUnreadableCode, "Sai mật khẩu file, hoặc file hỏng, thiếu đuôi.");

    public static BusinessRuleException ModuleNotInFile(IEnumerable<string> modulesInFile) =>
        new(BusinessRuleKind.Invalid, ModuleNotInFileCode, $"File không có phần cần nạp. File chỉ có: {string.Join(", ", modulesInFile)}.");

    // Trường hợp 47
    public static BusinessRuleException SchemaMismatch(string fileAppVersion) =>
        new(
            BusinessRuleKind.Conflict,
            SchemaMismatchCode,
            $"File do bản app khác tạo, khác cấu trúc dữ liệu. Nạp bằng đúng bản app \"{fileAppVersion}\" rồi mới cập nhật app.");

    public static BusinessRuleException ModuleNotEmpty(string moduleName) =>
        new(BusinessRuleKind.Conflict, ModuleNotEmptyCode, $"Phần {moduleName} đã có dữ liệu. Lệnh này chỉ nạp vào phần còn trống.");

    public static BusinessRuleException ShopMismatch(string fileShopName) =>
        new(
            BusinessRuleKind.Conflict,
            ShopMismatchCode,
            $"File là của tiệm \"{fileShopName}\", khác tiệm đang có trên hệ thống. Nạp vào cơ sở dữ liệu mới, không chạy init trước.");

    public static BusinessRuleException AccountsMismatch(IEnumerable<string> usernames) =>
        new(
            BusinessRuleKind.Conflict,
            AccountsMismatchCode,
            $"Hệ thống có tài khoản không khớp với file: {string.Join(", ", usernames)}. Phải nạp trước khi tạo người dùng nào.");

    public static BusinessRuleException TestDataReset(string moduleName) =>
        new(BusinessRuleKind.Conflict, TestDataResetCode, $"Phần {moduleName} đã xoá dữ liệu thử sau khi tạo file này.");

    public static BusinessRuleException NotNewer(string moduleName) =>
        new(
            BusinessRuleKind.Conflict,
            NotNewerCode,
            $"Phần {moduleName} của file không mới hơn hệ thống, hoặc hệ thống vừa có dữ liệu mới. Kiểm tra lại file.");

    public static BusinessRuleException WrongShopName() =>
        new(BusinessRuleKind.Invalid, WrongShopNameCode, "Tên tiệm gõ lại không đúng.");

    public static BusinessRuleException SystemBusy() =>
        new(BusinessRuleKind.Conflict, SystemBusyCode, "Hệ thống đang có máy ghi dữ liệu. Chờ ít phút rồi nạp lại.");
}
