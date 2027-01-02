using AppManagers.Shared.Common;

namespace AppManagers.Shared.Trash;

/// <summary>Lỗi chung của Thùng rác (docs/design/glossary.md, "Mã lỗi nghiệp vụ").</summary>
public static class TrashErrors
{
    public const string EntryNotFoundCode = "TRASH_ENTRY_NOT_FOUND";
    public const string ExpiredCode = "TRASH_EXPIRED";
    public const string ImpactChangedCode = "IMPACT_CHANGED";
    public const string NameMismatchCode = "CONFIRMED_NAME_MISMATCH";
    public const string DeletionForbiddenCode = "DELETION_FORBIDDEN";
    public const string NotDeletableCode = "NOT_DELETABLE";
    public const string RestoreDependencyCode = "RESTORE_DEPENDENCY";
    public const string NotFoundCode = "DELETION_TARGET_NOT_FOUND";

    public static BusinessRuleException TargetNotFound() =>
        new(BusinessRuleKind.NotFound, NotFoundCode, "Không có mục này, hoặc đã xoá rồi.");

    public static BusinessRuleException EntryNotFound() =>
        new(BusinessRuleKind.NotFound, EntryNotFoundCode, "Mục này không còn trong Thùng rác.");

    public static BusinessRuleException Expired() =>
        new(BusinessRuleKind.Conflict, ExpiredCode, "Đã xoá quá 30 ngày, không khôi phục được nữa.");

    public static BusinessRuleException ImpactChanged() =>
        new(BusinessRuleKind.Conflict, ImpactChangedCode, "Dữ liệu vừa thay đổi. Xem lại ảnh hưởng rồi xác nhận lại.");

    public static BusinessRuleException NameMismatch() =>
        new(BusinessRuleKind.Invalid, NameMismatchCode, "Chữ gõ lại chưa đúng.");

    public static BusinessRuleException DeletionForbidden() =>
        new(BusinessRuleKind.Forbidden, DeletionForbiddenCode, "Mục đã có dữ liệu chỉ cấp cao nhất và quản trị xoá, khôi phục được.");

    /// <param name="reason">Vì sao và làm gì trước, hiện thẳng cho người dùng.</param>
    public static BusinessRuleException NotDeletable(string reason) =>
        new(BusinessRuleKind.Conflict, NotDeletableCode, reason, new Dictionary<string, object?> { ["reason"] = reason });

    public static BusinessRuleException RestoreDependency(string reason) =>
        new(BusinessRuleKind.Conflict, RestoreDependencyCode, reason, new Dictionary<string, object?> { ["reason"] = reason });
}
