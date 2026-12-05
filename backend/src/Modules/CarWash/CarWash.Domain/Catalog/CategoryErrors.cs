using AppManagers.Shared.Common;

namespace CarWash.Domain.Catalog;

/// <summary>Mã lỗi thư mục (.claude/glossary.md), câu báo theo M10.</summary>
public static class CategoryErrors
{
    public const string NotFoundCode = "CATEGORY_NOT_FOUND";
    public const string NameTakenCode = "CATEGORY_NAME_TAKEN";
    public const string InvalidParentCode = "INVALID_PARENT_CATEGORY";
    public const string HasChildrenCode = "CATEGORY_HAS_CHILDREN";
    public const string HasProductsCode = "CATEGORY_HAS_PRODUCTS";
    public const string HasSalesCode = "CATEGORY_HAS_SALES";

    /// <summary>Tên trường kèm theo lỗi <see cref="HasProductsCode"/>, để React ghép câu "Thư mục còn 5 sản phẩm".</summary>
    public const string ProductCountDetail = "productCount";

    public static BusinessRuleException NotFound() =>
        new(BusinessRuleKind.NotFound, NotFoundCode, "Không có thư mục này. Có thể máy khác vừa xoá.");

    public static BusinessRuleException NameTaken() =>
        new(BusinessRuleKind.Conflict, NameTakenCode, "Đã có thư mục cùng tên ở đây.");

    public static BusinessRuleException ParentIsChild() =>
        new(BusinessRuleKind.Invalid, InvalidParentCode, "Chỉ chọn được thư mục cấp 1 làm thư mục cha. Thư mục chỉ có 2 cấp.");

    public static BusinessRuleException OwnParent() =>
        new(BusinessRuleKind.Invalid, InvalidParentCode, "Thư mục không làm thư mục cha của chính nó được.");

    public static BusinessRuleException ParentHasChildren() =>
        new(BusinessRuleKind.Invalid, InvalidParentCode, "Thư mục đang có thư mục con nên không chuyển vào thư mục khác được.");

    public static BusinessRuleException HasChildren() =>
        new(BusinessRuleKind.Conflict, HasChildrenCode, "Thư mục còn thư mục con. Hãy chuyển hoặc xoá thư mục con trước.");

    public static BusinessRuleException HasProducts(int productCount) =>
        new(
            BusinessRuleKind.Conflict,
            HasProductsCode,
            $"Thư mục còn {productCount} sản phẩm. Hãy chuyển sản phẩm hoặc ẩn thư mục.",
            new Dictionary<string, object?> { [ProductCountDetail] = productCount });

    public static BusinessRuleException HasSales() =>
        new(BusinessRuleKind.Conflict, HasSalesCode, "Thư mục đã có hàng bán nên không xoá được, chỉ ẩn được.");
}
