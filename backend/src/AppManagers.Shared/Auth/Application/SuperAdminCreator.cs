using System.Globalization;
using System.Text;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Auth.Domain;
using AppManagers.Shared.Common;

namespace AppManagers.Shared.Auth.Application;

/// <summary>
/// Lệnh create-super-admin (mục 2.1, 16.6): tạo tài khoản cấp cao nhất duy nhất. Đã có thì từ chối.
/// Tài khoản chủ tiệm đang có giữ nguyên (D12).
/// </summary>
public sealed class SuperAdminCreator(
    IUnitOfWork unitOfWork,
    IRowLocks rowLocks,
    IUserRepository users,
    IPasswordHasher passwordHasher,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public const string SuperAdminExistsCode = "SUPER_ADMIN_EXISTS";

    // Cùng khoá với thêm người dùng ở M20, để tên đăng nhập trùng được báo rõ thay vì lỗi ràng buộc
    private const string UsernameLockScope = "users.username";

    /// <returns>Id của tài khoản cấp cao nhất.</returns>
    public Task<long> CreateAsync(CreateSuperAdminRequest request, CancellationToken cancellationToken)
    {
        // Kiểm tra trước khi băm: sau khi băm không biết mật khẩu dài bao nhiêu
        User.EnsurePasswordAllowed(request.Password);
        var passwordHash = passwordHasher.Hash(request.Password);

        return unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Tạo entity trước: tên sai thì báo lỗi đó, không báo "đã có"
                var superAdmin = User.Create(
                    request.Username, request.LastName, request.FirstName, passwordHash, UserRole.SuperAdmin, timeProvider.GetUtcNow());

                // Hai lần chạy cùng lúc: chỉ mục ux_users_super_admin chặn lần sau, UnitOfWork đổi thành SuperAdminExists
                if (await users.AnyWithRoleAsync(UserRole.SuperAdmin, transactionToken))
                {
                    throw SuperAdminExists();
                }

                await rowLocks.LockNamedAsync(UsernameLockScope, superAdmin.Username, transactionToken);
                if (await users.UsernameExistsAsync(superAdmin.Username, transactionToken))
                {
                    throw UserErrors.UsernameTaken();
                }

                users.Add(superAdmin);

                // Lưu để có id ghi vào nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                UserAudit.LogCreated(auditLogger, superAdmin);
                return superAdmin.Id;
            },
            cancellationToken);
    }

    public static BusinessRuleException SuperAdminExists() =>
        new(
            BusinessRuleKind.Conflict,
            SuperAdminExistsCode,
            "Đã có tài khoản cấp cao nhất. Quên mật khẩu thì dùng lệnh reset-password.");
}

public sealed record CreateSuperAdminRequest(string Username, string? LastName, string FirstName, string Password)
{
    // Record tự in mọi thuộc tính khi ToString; lỡ ghi request vào log thì không lộ mật khẩu (mục 11.3)
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append(CultureInfo.InvariantCulture, $"Username = {Username}, LastName = {LastName}, FirstName = {FirstName}, Password = ***");
        return true;
    }
}
