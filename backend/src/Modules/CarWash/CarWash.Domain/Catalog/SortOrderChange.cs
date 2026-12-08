namespace CarWash.Domain.Catalog;

/// <summary>Thứ tự của một danh mục trước và sau khi đưa lên trên hoặc xuống dưới (T32).</summary>
public sealed record SortOrderChange(int OldSortOrder, int NewSortOrder);
