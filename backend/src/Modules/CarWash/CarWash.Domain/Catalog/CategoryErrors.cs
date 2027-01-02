using AppManagers.Shared.Common;

namespace CarWash.Domain.Catalog;

/// <summary>Mã lỗi danh mục (docs/design/glossary.md), câu báo theo M10.</summary>
public static class CategoryErrors
{
    public const string NotFoundCode = "CATEGORY_NOT_FOUND";
    public const string NameTakenCode = "CATEGORY_NAME_TAKEN";
    public const string InvalidParentCode = "INVALID_PARENT_CATEGORY";

    /// <summary>Tên trường kèm theo lỗi <see cref="HasProductsCode"/>, để React ghép câu "Danh mục còn 5 hàng hoá".</summary>
    public const string ProductCountDetail = "productCount";

    public static BusinessRuleException NotFound() =>
        new(BusinessRuleKind.NotFound, NotFoundCode, "Không có danh mục này. Có thể máy khác vừa xoá.");

    public static BusinessRuleException NameTaken() =>
        new(BusinessRuleKind.Conflict, NameTakenCode, "Đã có danh mục cùng tên ở đây.");

    public static BusinessRuleException ParentIsChild() =>
        new(BusinessRuleKind.Invalid, InvalidParentCode, "Chỉ chọn được danh mục cấp 1 làm danh mục cha. Danh mục chỉ có 2 cấp.");

    public static BusinessRuleException OwnParent() =>
        new(BusinessRuleKind.Invalid, InvalidParentCode, "Danh mục không làm danh mục cha của chính nó được.");

    public static BusinessRuleException ParentHasChildren() =>
        new(BusinessRuleKind.Invalid, InvalidParentCode, "Danh mục đang có danh mục con nên không chuyển vào danh mục khác được.");

}
