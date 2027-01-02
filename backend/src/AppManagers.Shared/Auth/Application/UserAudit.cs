using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

/// <summary>Tên việc và nội dung nhật ký về người dùng (docs/design/glossary.md), một chỗ cho lệnh init, M20 và đổi mật khẩu.</summary>
public static class UserAudit
{
    public const string UsersTable = "users";

    public const string CreateUserAction = "CREATE_USER";
    public const string UpdateUserAction = "UPDATE_USER";
    public const string LockUserAction = "LOCK_USER";
    public const string UnlockUserAction = "UNLOCK_USER";
    public const string DeleteUserAction = "DELETE_USER";
    public const string RestoreUserAction = "RESTORE_USER";
    public const string ChangePasswordAction = "CHANGE_PASSWORD";
    public const string ResetPasswordAction = "RESET_PASSWORD";
    public const string LoginAction = "LOGIN";
    public const string TemporarilyLockUserAction = "TEMPORARILY_LOCK_USER";

    /// <summary>Không ghi mật khẩu hay mã băm (mục 16.2).</summary>
    public static void LogCreated(IAuditLogger auditLogger, User user) =>
        auditLogger.Log(CreateUserAction, UsersTable, user.Id, null, new { user.Username, user.LastName, user.FirstName, user.Role });

    /// <summary>Mục 11.5: kèm máy để chủ tiệm biết đăng nhập từ đâu. Không ghi mật khẩu hay mã phiên.</summary>
    public static void LogLogin(IAuditLogger auditLogger, User user, Device device) =>
        auditLogger.LogByUser(user.Id, LoginAction, UsersTable, user.Id, null, new { deviceCode = device.Code, deviceName = device.Name });

    /// <summary>
    /// Ghi một lần sai mật khẩu (M01, T22). Lần sai làm khoá tạm thì ghi nhật ký một lần (mục 11.5), không ghi từng lần sai.
    /// Chỉ gọi khi người dùng chưa bị khoá tạm.
    /// </summary>
    /// <returns>Người dùng đã bị khoá tạm sau lần sai này chưa.</returns>
    public static bool RecordFailedLogin(IAuditLogger auditLogger, User user, DateTimeOffset now)
    {
        user.RecordFailedLogin(now);
        if (!user.IsTemporarilyLocked(now))
        {
            return false;
        }

        auditLogger.LogBySystem(TemporarilyLockUserAction, UsersTable, user.Id, null, new { user.LockedUntil });
        return true;
    }
}
