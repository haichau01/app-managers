using AppManagers.Shared.Common;
using CarWash.Domain.Common;

namespace CarWash.Domain.Catalog;

/// <summary>
/// Danh mục, tối đa 2 cấp (mục 9.3, thu_muc; F39). Quy tắc cần đọc danh mục khác (2 cấp, không trùng tên)
/// nằm ở <see cref="CategoryTree"/>, nên mọi thay đổi đi qua đó.
/// </summary>
public sealed class Category
{
    public const int MaxNameLength = 50;

    private const string NameDescription = "Tên danh mục";

    private Category()
    {
    }

    /// <summary>Danh mục cha (cấp 1), hiện trên menu bán hàng. Dùng cho dữ liệu ban đầu (9.5).</summary>
    public static Category CreateTopLevel(string name, int sortOrder, DateTimeOffset now) => Create(name, parentId: null, sortOrder, now);

    public long Id { get; private set; }

    public long? ParentId { get; private set; }

    public string Name { get; private set; } = null!;

    public int SortOrder { get; private set; }

    public bool IsHidden { get; private set; }

    public BusinessLine BusinessLine { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public bool IsTopLevel => ParentId is null;

    internal static string ValidName(string name) => NameRules.RequireName(name, MaxNameLength, NameDescription);

    internal static Category Create(string name, long? parentId, int sortOrder, DateTimeOffset now) => new()
    {
        Name = ValidName(name),
        ParentId = parentId,
        SortOrder = sortOrder,
        BusinessLine = BusinessLine.CarWash,
        CreatedAt = now,
        UpdatedAt = now,
    };

    internal void Rename(string validName, DateTimeOffset now)
    {
        Name = validName;
        UpdatedAt = now;
    }

    internal void MoveTo(long? parentId, int sortOrder, DateTimeOffset now)
    {
        ParentId = parentId;
        SortOrder = sortOrder;
        UpdatedAt = now;
    }

    internal void PlaceAt(int sortOrder, DateTimeOffset now)
    {
        SortOrder = sortOrder;
        UpdatedAt = now;
    }

    internal void Hide(DateTimeOffset now)
    {
        IsHidden = true;
        UpdatedAt = now;
    }

    internal void Show(DateTimeOffset now)
    {
        IsHidden = false;
        UpdatedAt = now;
    }
}
