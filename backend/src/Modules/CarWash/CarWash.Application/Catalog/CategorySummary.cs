namespace CarWash.Application.Catalog;

/// <summary>Một dòng ở M10. Chỉ chủ tiệm xem.</summary>
public sealed record CategorySummary(long Id, long? ParentId, string Name, int SortOrder, bool IsHidden, int OnSaleProductCount);
