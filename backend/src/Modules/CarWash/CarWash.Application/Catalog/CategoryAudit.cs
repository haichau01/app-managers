namespace CarWash.Application.Catalog;

/// <summary>Tên việc nhật ký về danh mục (docs/design/glossary.md).</summary>
internal static class CategoryAudit
{
    public const string CategoriesTable = "categories";

    public const string CreateAction = "CREATE_CATEGORY";
    public const string UpdateAction = "UPDATE_CATEGORY";
    public const string ReorderAction = "REORDER_CATEGORY";
    public const string DeleteAction = "DELETE_CATEGORY";
}
