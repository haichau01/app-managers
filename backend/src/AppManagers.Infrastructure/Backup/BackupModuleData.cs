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
    /// <summary>
    /// Bảng có dòng bị xoá hẳn trong lúc dùng app (mục 4.11, quy tắc 4). Bảng khác mà file thiếu dòng thì là rẽ nhánh,
    /// nên quên khai ở đây chỉ làm app từ chối nạp, không làm mất dữ liệu.
    /// </summary>
    public required IReadOnlyList<Type> DeletableTypes { get; init; }

    /// <summary>
    /// Bản ghi gốc mà xoá thì mất luôn mọi dòng thuộc nó ở mọi bảng, kể cả hoá đơn và phiếu (PF25). Chỉ tin dòng nhật ký xoá ở
    /// <see cref="OwnAuditLogType"/>, không suy từ việc file thiếu dòng: suy sai thì mất hoá đơn.
    /// </summary>
    public BackupDeletableOwner? DeletableOwner { get; init; }

    /// <summary>Bảng ghi lại từng dòng đã xoá hẳn từ Thùng rác (F54, PF26): bằng chứng bên kia đã xoá, không phải thiếu.</summary>
    public required Type PurgedRowType { get; init; }

    /// <summary>Các loại bản ghi hiện ở kết quả kiểm tra file (M26). Bảng không có ở đây gom vào "other".</summary>
    public required IReadOnlyList<BackupRecordGroup> RecordGroups { get; init; }

    /// <summary>Nhật ký riêng của phần này: giữ cả hai bên, không tính vào phép so (mục 4.11, quy tắc 5).</summary>
    public Type? OwnAuditLogType { get; init; }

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

/// <param name="Name">Tên ở API, ví dụ "orders".</param>
public sealed record BackupRecordGroup(string Name, IReadOnlyList<Type> EntityTypes);

/// <param name="DeleteAction">Tên việc trong nhật ký khi xoá bản ghi gốc.</param>
public sealed record BackupDeletableOwner(Type OwnerType, string DeleteAction);
