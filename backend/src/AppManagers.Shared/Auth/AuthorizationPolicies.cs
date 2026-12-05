namespace AppManagers.Shared.Auth;

/// <summary>
/// Tên chính sách quyền theo bảng 2.2. Host đăng ký chính sách; module dùng tên này cho endpoint của mình
/// mà không phải tham chiếu Host.
/// </summary>
public static class AuthorizationPolicies
{
    /// <summary>Phần riêng của chủ tiệm.</summary>
    public const string Owner = "Owner";
}
