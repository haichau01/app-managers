namespace CarWash.Application.Catalog;

/// <summary>Tên việc nhật ký về sản phẩm (.claude/glossary.md).</summary>
internal static class ProductAudit
{
    public const string ProductsTable = "products";

    public const string CreateAction = "CREATE_PRODUCT";
    public const string UpdateAction = "UPDATE_PRODUCT";
    public const string DeleteAction = "DELETE_PRODUCT";
}
