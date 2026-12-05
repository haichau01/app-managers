namespace CarWash.Domain.Catalog;

/// <summary>
/// Mọi thư mục của một mảng, nạp sau khi đã khoá cây thư mục (mục 3 kế hoạch bước 8). Giữ các quy tắc phải đọc
/// thư mục khác: tối đa 2 cấp (F39) và không trùng tên trong cùng thư mục cha, không phân biệt hoa thường (M10).
/// </summary>
public sealed class CategoryTree(IReadOnlyList<Category> categories)
{
    // Tên đã qua NameRules nên cùng dạng NFC; chữ tiếng Việt tổ hợp sẵn so hoa thường được theo từng ký tự.
    // PostgreSQL so bằng collation ICU, là lớp chặn cuối
    private static readonly StringComparer NameComparer = StringComparer.OrdinalIgnoreCase;

    private const int FirstSortOrder = 1;

    public Category Get(long categoryId) =>
        categories.SingleOrDefault(category => category.Id == categoryId) ?? throw CategoryErrors.NotFound();

    public bool HasChildren(long categoryId) => categories.Any(category => category.ParentId == categoryId);

    /// <summary>Thư mục mới đứng cuối nhóm cùng cha. Người gọi thêm thư mục trả về vào repository.</summary>
    public Category Add(string name, long? parentId, DateTimeOffset now)
    {
        var validName = Category.ValidName(name);
        if (parentId is { } id)
        {
            EnsureCanBeParent(id);
        }

        EnsureNameAvailable(validName, parentId, exceptCategoryId: null);
        return Category.Create(validName, parentId, NextSortOrder(parentId), now);
    }

    public void Rename(long categoryId, string name, DateTimeOffset now)
    {
        var category = Get(categoryId);
        var validName = Category.ValidName(name);
        if (validName == category.Name)
        {
            return;
        }

        EnsureNameAvailable(validName, category.ParentId, exceptCategoryId: category.Id);
        category.Rename(validName, now);
    }

    /// <summary>Chuyển sang thư mục cha khác, hoặc thành thư mục cấp 1 khi <paramref name="parentId"/> trống; đứng cuối nhóm mới.</summary>
    public void MoveTo(long categoryId, long? parentId, DateTimeOffset now)
    {
        var category = Get(categoryId);
        if (category.ParentId == parentId)
        {
            return;
        }

        if (parentId is { } id)
        {
            if (id == category.Id)
            {
                throw CategoryErrors.OwnParent();
            }

            EnsureCanBeParent(id);

            // Thư mục có con mà thành con thì con của nó thành cấp 3
            if (HasChildren(category.Id))
            {
                throw CategoryErrors.ParentHasChildren();
            }
        }

        EnsureNameAvailable(category.Name, parentId, exceptCategoryId: category.Id);
        category.MoveTo(parentId, NextSortOrder(parentId), now);
    }

    /// <returns>Có đổi hay không; đã ẩn thì không đổi.</returns>
    public bool Hide(long categoryId, DateTimeOffset now)
    {
        var category = Get(categoryId);
        if (category.IsHidden)
        {
            return false;
        }

        // T33: không đụng thư mục con; con coi như ẩn khi cha ẩn, hiện lại cha thì con trở về như trước
        category.Hide(now);
        return true;
    }

    /// <returns>Có đổi hay không; đang hiện thì không đổi.</returns>
    public bool Show(long categoryId, DateTimeOffset now)
    {
        var category = Get(categoryId);
        if (!category.IsHidden)
        {
            return false;
        }

        category.Show(now);
        return true;
    }

    /// <summary>Thư mục còn con thì không xoá (M10). Sản phẩm và hàng đã bán do use case kiểm tra.</summary>
    public Category GetDeletable(long categoryId)
    {
        var category = Get(categoryId);
        if (HasChildren(category.Id))
        {
            throw CategoryErrors.HasChildren();
        }

        return category;
    }

    /// <summary>Đổi chỗ với thư mục đứng ngay trên trong nhóm cùng cha (T32). Đã đứng đầu thì không đổi.</summary>
    /// <returns>Thứ tự cũ và mới của thư mục được chuyển, để ghi nhật ký; trống nếu không đổi.</returns>
    public SortOrderChange? MoveUp(long categoryId, DateTimeOffset now) => SwapWithNeighbour(categoryId, offset: -1, now);

    /// <summary>Đổi chỗ với thư mục đứng ngay dưới trong nhóm cùng cha (T32). Đã đứng cuối thì không đổi.</summary>
    /// <returns>Như <see cref="MoveUp"/>.</returns>
    public SortOrderChange? MoveDown(long categoryId, DateTimeOffset now) => SwapWithNeighbour(categoryId, offset: 1, now);

    private SortOrderChange? SwapWithNeighbour(long categoryId, int offset, DateTimeOffset now)
    {
        var category = Get(categoryId);
        var siblings = SiblingsInOrder(category.ParentId);
        var position = siblings.IndexOf(category);
        var neighbourPosition = position + offset;
        if (neighbourPosition < 0 || neighbourPosition >= siblings.Count)
        {
            return null;
        }

        var oldSortOrder = category.SortOrder;
        (siblings[position], siblings[neighbourPosition]) = (siblings[neighbourPosition], siblings[position]);

        // Đánh số lại cả nhóm từ 1: thứ tự cũ có thể có chỗ trống (sau khi chuyển, xoá) hay số trùng
        for (var index = 0; index < siblings.Count; index++)
        {
            var sortOrder = FirstSortOrder + index;
            if (siblings[index].SortOrder != sortOrder)
            {
                siblings[index].PlaceAt(sortOrder, now);
            }
        }

        return new SortOrderChange(oldSortOrder, category.SortOrder);
    }

    private void EnsureCanBeParent(long parentId)
    {
        var parent = categories.SingleOrDefault(category => category.Id == parentId) ?? throw CategoryErrors.NotFound();
        if (!parent.IsTopLevel)
        {
            throw CategoryErrors.ParentIsChild();
        }
    }

    private void EnsureNameAvailable(string name, long? parentId, long? exceptCategoryId)
    {
        var isTaken = categories.Any(category =>
            category.ParentId == parentId
            && category.Id != exceptCategoryId
            && NameComparer.Equals(category.Name, name));
        if (isTaken)
        {
            throw CategoryErrors.NameTaken();
        }
    }

    private int NextSortOrder(long? parentId)
    {
        var siblings = categories.Where(category => category.ParentId == parentId).ToList();
        return siblings.Count == 0 ? FirstSortOrder : siblings.Max(category => category.SortOrder) + 1;
    }

    // Cùng thứ tự với danh sách M10 trả về: theo thứ tự, rồi theo id
    private List<Category> SiblingsInOrder(long? parentId) =>
        categories
            .Where(category => category.ParentId == parentId)
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.Id)
            .ToList();
}
