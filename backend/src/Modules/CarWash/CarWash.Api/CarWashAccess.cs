using System.Security.Claims;
using AppManagers.Shared.Auth;

namespace CarWash.Api;

/// <summary>
/// Nơi duy nhất hỏi "người này có phải người quản lý tiệm không": chủ tiệm, quản trị hoặc cấp cao nhất (thấy tổng nợ, giá vốn, đơn của người khác; bảng 2.2).
/// Gom về một chỗ để thêm vai trò mới chỉ sửa ở đây, không sót chỗ nào coi nhầm là thu ngân.
/// </summary>
internal static class CarWashAccess
{
#pragma warning disable RS0030 // Nơi duy nhất được hỏi vai trò trực tiếp
    public static bool IsManager(ClaimsPrincipal user) =>
        user.IsInRole(AuthorizationPolicies.OwnerRole)
        || user.IsInRole(AuthorizationPolicies.AdministratorRole)
        || user.IsInRole(AuthorizationPolicies.SuperAdminRole);

    /// <summary>Quản trị, cấp cao nhất: xoá được cả mục đã có dữ liệu (F54, bảng 2.2).</summary>
    public static bool IsAdministrator(ClaimsPrincipal user) =>
        user.IsInRole(AuthorizationPolicies.AdministratorRole) || user.IsInRole(AuthorizationPolicies.SuperAdminRole);
#pragma warning restore RS0030
}
