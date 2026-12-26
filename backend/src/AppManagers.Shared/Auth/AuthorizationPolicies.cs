using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth;

/// <summary>
/// Tên chính sách quyền theo bảng 2.2. Host đăng ký chính sách; module dùng tên này cho endpoint của mình
/// mà không phải tham chiếu Host.
/// </summary>
public static class AuthorizationPolicies
{
    /// <summary>Phần riêng của chủ tiệm; cấp cao nhất có mọi quyền của chủ tiệm (bảng 2.2).</summary>
    public const string Owner = "Owner";

    /// <summary>Cấp cao nhất và quản trị: tải, nạp bản sao lưu, xem nhật ký (mục 2.1, 2.2, 4.11).</summary>
    public const string SuperAdmin = "SuperAdmin";

    /// <summary>
    /// Mọi API rửa xe: chỉ vai trò của tiệm và cấp cao nhất. Đặt một lần cho cả nhóm /api/car-wash, để vai trò của module khác
    /// (quản lý khu trọ) không gọi được API rửa xe.
    /// </summary>
    public const string CarWashUsers = "CarWashUsers";

    /// <summary>Giá trị claim vai trò của chủ tiệm, để module kiểm tra quyền theo dữ liệu (Host ghi claim theo UserRole).</summary>
    public const string OwnerRole = nameof(UserRole.Owner);

    /// <summary>Giá trị claim vai trò của thu ngân.</summary>
    public const string CashierRole = nameof(UserRole.Cashier);

    /// <summary>Giá trị claim vai trò của cấp cao nhất.</summary>
    public const string SuperAdminRole = nameof(UserRole.SuperAdmin);

    /// <summary>Giá trị claim vai trò của quản trị.</summary>
    public const string AdministratorRole = nameof(UserRole.Administrator);
}
