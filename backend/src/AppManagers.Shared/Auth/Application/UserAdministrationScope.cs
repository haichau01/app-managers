using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

/// <summary>
/// Phạm vi của trang quản trị rửa xe (M20, `/api/users`; bảng 2.2, sửa ở 1.33). Phòng trọ có trang quản trị riêng,
/// nên trang này chỉ thấy tài khoản của tiệm.
/// </summary>
public static class UserAdministrationScope
{
    /// <summary>Tài khoản trang thấy, sửa được. Cấp cao nhất và quản lý khu không hiện; chạm tới thì như không có.</summary>
    public static bool IsCarWashAccount(UserRole role) => role is UserRole.Owner or UserRole.Cashier;

    /// <summary>Người được quản lý tài khoản của tiệm: chủ tiệm, và cấp cao nhất có mọi quyền của chủ tiệm.</summary>
    public static bool CanAdministerCarWash(UserRole actorRole) => actorRole is UserRole.Owner or UserRole.SuperAdmin;

    /// <summary>Chủ tiệm chỉ tạo mới được thu ngân; cấp cao nhất tạo cả chủ tiệm (bảng 2.2).</summary>
    public static bool CanCreate(UserRole actorRole, UserRole newRole) => actorRole switch
    {
        UserRole.SuperAdmin => IsCarWashAccount(newRole),
        UserRole.Owner => newRole == UserRole.Cashier,
        _ => false,
    };
}
