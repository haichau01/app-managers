using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

/// <summary>
/// Phạm vi của trang quản trị rửa xe (M20, `/api/users`; bảng 2.2, sửa ở 1.33). Phòng trọ có trang quản trị riêng,
/// nên trang này chỉ thấy tài khoản của tiệm.
/// </summary>
public static class UserAdministrationScope
{
    /// <summary>Tài khoản trang thấy được. Cấp cao nhất và quản lý khu không hiện; chạm tới thì như không có.</summary>
    public static bool IsCarWashAccount(UserRole role) => role is UserRole.Owner or UserRole.Cashier or UserRole.Administrator;

    /// <summary>Người được quản lý tài khoản của tiệm: chủ tiệm và người có mọi quyền.</summary>
    public static bool CanAdministerCarWash(UserRole actorRole) => actorRole == UserRole.Owner || HasEveryRight(actorRole);

    /// <summary>
    /// Chủ tiệm không sửa, khoá được tài khoản quản trị: người đó vào được mọi nhà trọ, chủ tiệm chỉ quản lý rửa xe (bảng 2.2).
    /// </summary>
    public static bool CanAdminister(UserRole actorRole, UserRole targetRole) =>
        HasEveryRight(actorRole) || targetRole != UserRole.Administrator;

    /// <summary>Chủ tiệm chỉ tạo mới được thu ngân; quản trị, cấp cao nhất tạo cả chủ tiệm, quản trị (bảng 2.2).</summary>
    public static bool CanCreate(UserRole actorRole, UserRole newRole) =>
        HasEveryRight(actorRole) ? IsCarWashAccount(newRole) : actorRole == UserRole.Owner && newRole == UserRole.Cashier;

    /// <summary>
    /// Chỉ quản trị, cấp cao nhất đổi vai trò (bảng 2.2, 1.37). Chủ tiệm mà hạ được chủ tiệm khác thì sau đó đặt lại được mật khẩu của người đó.
    /// </summary>
    public static bool CanChangeRole(UserRole actorRole) => HasEveryRight(actorRole);

    /// <summary>
    /// Chủ tiệm chỉ đặt lại mật khẩu cho thu ngân (bảng 2.2, 1.37): có mật khẩu của chủ tiệm khác là vào được phòng trọ giao cho người đó.
    /// </summary>
    public static bool CanResetPassword(UserRole actorRole, UserRole targetRole) =>
        HasEveryRight(actorRole) || targetRole == UserRole.Cashier;

    private static bool HasEveryRight(UserRole role) => role is UserRole.SuperAdmin or UserRole.Administrator;
}
