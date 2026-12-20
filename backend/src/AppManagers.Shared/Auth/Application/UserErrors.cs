using AppManagers.Shared.Common;

namespace AppManagers.Shared.Auth.Application;

/// <summary>Mã lỗi khi quản lý người dùng (docs/design/glossary.md), dùng chung cho M20 và lệnh admin.</summary>
public static class UserErrors
{
    public const string UsernameTakenCode = "USERNAME_TAKEN";
    public const string LastOwnerCode = "LAST_OWNER";
    public const string CannotChangeSelfCode = "CANNOT_CHANGE_SELF";
    public const string UserNotFoundCode = "USER_NOT_FOUND";

    // Mã chung "không có quyền": React đã có câu báo cho mã này
    public const string NoLongerOwnerCode = "FORBIDDEN";

    public static BusinessRuleException UsernameTaken() =>
        new(BusinessRuleKind.Conflict, UsernameTakenCode, "Tên đăng nhập này đã có người dùng.");

    internal static BusinessRuleException LastOwner(string message) =>
        new(BusinessRuleKind.Conflict, LastOwnerCode, message);

    // T29
    internal static BusinessRuleException CannotChangeSelf() =>
        new(BusinessRuleKind.Forbidden, CannotChangeSelfCode, "Không tự khoá, tự đổi vai trò hay tự đặt lại mật khẩu của mình. Nhờ chủ tiệm khác hoặc quản trị làm.");

    public static BusinessRuleException UserNotFound(string message = "Không có người dùng này.") =>
        new(BusinessRuleKind.NotFound, UserNotFoundCode, message);

    // Bảng 2.2: chủ tiệm chỉ tạo mới được thu ngân; không đổi vai trò sang cấp cao nhất, quản lý khu (mục 2.1)
    internal static BusinessRuleException RoleNotAllowed() =>
        new(BusinessRuleKind.Forbidden, NoLongerOwnerCode, "Bạn không chọn được vai trò này.");

    // Bảng 2.2 (1.37)
    internal static BusinessRuleException SuperAdminOnly() =>
        new(BusinessRuleKind.Forbidden, NoLongerOwnerCode, "Chỉ tài khoản quản trị cấp cao nhất làm được việc này.");

    internal static BusinessRuleException NoLongerOwner() =>
        new(BusinessRuleKind.Forbidden, NoLongerOwnerCode, "Bạn không còn quyền chủ tiệm.");
}
