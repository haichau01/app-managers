namespace CarWash.Domain.Catalog;

/// <summary>Thứ tự của một thư mục trước và sau khi đưa lên trên hoặc xuống dưới (T32).</summary>
public sealed record SortOrderChange(int OldSortOrder, int NewSortOrder);
