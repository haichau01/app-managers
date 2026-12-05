using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

/// <summary>Tên việc và nội dung nhật ký về người dùng (.claude/glossary.md), một chỗ cho lệnh init, M20 và đổi mật khẩu.</summary>
internal static class UserAudit
{
    public const string UsersTable = "users";

    public const string CreateUserAction = "CREATE_USER";
    public const string UpdateUserAction = "UPDATE_USER";
    public const string LockUserAction = "LOCK_USER";
    public const string UnlockUserAction = "UNLOCK_USER";
    public const string ChangePasswordAction = "CHANGE_PASSWORD";
    public const string ResetPasswordAction = "RESET_PASSWORD";

    /// <summary>Không ghi mật khẩu hay mã băm (mục 16.2).</summary>
    public static void LogCreated(IAuditLogger auditLogger, User user) =>
        auditLogger.Log(CreateUserAction, UsersTable, user.Id, null, new { user.Username, user.LastName, user.FirstName, user.Role });
}
