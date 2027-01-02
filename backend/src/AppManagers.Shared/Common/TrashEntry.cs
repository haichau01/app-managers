namespace AppManagers.Shared.Common;

/// <summary>
/// Một lần xoá trong Thùng rác (mục 9.3, thung_rac). Mọi bản ghi bị xoá cùng lần trỏ về dòng này, nên khôi phục trả lại đúng những gì
/// đã mất ở lần đó. Mỗi module có bảng riêng.
/// </summary>
public abstract class TrashEntry
{
    /// <summary>Thời gian khôi phục được; hết hạn thì xoá hẳn.</summary>
    public static readonly TimeSpan Retention = TimeSpan.FromDays(30);

    public const int MaxNameLength = 200;

    protected TrashEntry()
    {
    }

    protected TrashEntry(long entityId, string name, long deletedById, DateTimeOffset now)
    {
        EntityId = entityId;
        Name = name.Length <= MaxNameLength ? name : name[..MaxNameLength];
        DeletedById = deletedById;
        DeletedAt = now;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public long Id { get; private set; }

    /// <summary>Mục người dùng bấm xoá.</summary>
    public long EntityId { get; private set; }

    public string Name { get; private set; } = null!;

    /// <summary>Trống khi xoá trước lúc có Thùng rác.</summary>
    public long? DeletedById { get; private set; }

    public DateTimeOffset DeletedAt { get; private set; }

    /// <summary>
    /// Đã xoá hẳn nhưng hoá đơn, phiếu cũ còn cần tên của mục dùng chung: dòng của mục đó chỉ còn tên và trỏ về đây mãi.
    /// </summary>
    public DateTimeOffset? PurgedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public bool IsExpired(DateTimeOffset now) => DeletedAt + Retention <= now;

    public void KeepNameOnly(DateTimeOffset now)
    {
        PurgedAt = now;
        UpdatedAt = now;
    }
}

/// <summary>
/// Bản ghi đã xoá hẳn (mục 9.3, ban_ghi_da_xoa). Nạp bản sao lưu dựa vào đây để biết bên kia đã xoá, không phải bị thiếu (mục 4.11, quy tắc 4).
/// </summary>
public abstract class PurgedRow
{
    public const int MaxTableNameLength = 63;

    public long Id { get; private set; }

    public string TableName { get; private set; } = null!;

    public long RowId { get; private set; }

    /// <summary>Hai máy chủ rẽ nhánh có thể cấp cùng id cho hai bản ghi; giờ tạo phân biệt chúng.</summary>
    public DateTimeOffset RowCreatedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
