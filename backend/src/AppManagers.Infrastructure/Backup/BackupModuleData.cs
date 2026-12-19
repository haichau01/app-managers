using System.Linq.Expressions;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Backup;
using AppManagers.Shared.Records;
using AppManagers.Shared.Settings.Domain;

namespace AppManagers.Infrastructure.Backup;

/// <summary>
/// Dữ liệu thuộc một phần của bản sao lưu. Mỗi module tự khai, để phần chung không phải biết bảng của module (mục 16.5).
/// Bảng dùng chung (người dùng, bộ đếm, nhật ký chung) được chia theo các trường bên dưới.
/// </summary>
/// <param name="EntityTypes">Bảng lấy trọn.</param>
/// <param name="AccountRoles">Tài khoản luôn có trong phần này. Người có tên trong dữ liệu thì tự được thêm.</param>
/// <param name="OwnsCounter">Bộ đếm mã của phần này; chỉ so với giá trị cố định, không dùng biến.</param>
/// <param name="SharedAuditLogs">Dòng nào của nhật ký chung.</param>
public sealed record BackupModuleData(
    BackupModule Module,
    IReadOnlyList<Type> EntityTypes,
    IReadOnlyList<UserRole> AccountRoles,
    Expression<Func<Counter, bool>> OwnsCounter,
    SharedAuditLogPart SharedAuditLogs)
{
    /// <summary>Mọi bảng của phần này trong file, đúng thứ tự BackupWriter ghi.</summary>
    internal IReadOnlyList<Type> EntityTypesInFile =>
        [typeof(ShopSettings), typeof(User), typeof(Counter), typeof(AuditLog), .. EntityTypes];
}

public enum SharedAuditLogPart
{
    /// <summary>Các dòng xem được ở M20.</summary>
    ShownInShopSettings,

    /// <summary>Các dòng còn lại: việc của quản lý khu, tài khoản ngoài tiệm.</summary>
    LeftOutOfShopSettings,
}
