using AppManagers.Shared.Common;
using CarWash.Domain.Common;

namespace CarWash.Domain.Catalog;

/// <summary>Thư mục, tối đa 2 cấp (mục 9.3, thu_muc).</summary>
public sealed class Category
{
    public const int MaxNameLength = 50;

    private Category()
    {
    }

    /// <summary>Thư mục cha (cấp 1), hiện trên menu bán hàng.</summary>
    public static Category CreateTopLevel(string name, int sortOrder, DateTimeOffset now) => new()
    {
        Name = NameRules.RequireName(name, MaxNameLength, "Tên thư mục"),
        SortOrder = sortOrder,
        BusinessLine = BusinessLine.CarWash,
        CreatedAt = now,
        UpdatedAt = now,
    };

    public long Id { get; private set; }

    public long? ParentId { get; private set; }

    public string Name { get; private set; } = null!;

    public int SortOrder { get; private set; }

    public bool IsHidden { get; private set; }

    public BusinessLine BusinessLine { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
