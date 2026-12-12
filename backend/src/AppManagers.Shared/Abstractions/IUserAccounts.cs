using System.Globalization;
using System.Text;
using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Abstractions;

/// <summary>
/// Tài khoản đăng nhập cho module có trang quản trị riêng (phòng trọ, PM14; kế hoạch phòng trọ, mục 1c).
/// Mọi hàm ghi trong transaction của người gọi, để tài khoản và dữ liệu của module cùng lưu hoặc cùng không lưu.
/// Người gọi tự kiểm tra quyền và tự ghi nhật ký vào bảng của module.
/// </summary>
public interface IUserAccounts
{
    /// <returns>Id của tài khoản mới.</returns>
    Task<long> CreateAsync(NewUserAccount account, CancellationToken cancellationToken);

    /// <summary>Khoá dòng người dùng đến hết transaction (bậc 7); không có thì trả null.</summary>
    Task<UserAccount?> FindForUpdateAsync(long userId, CancellationToken cancellationToken);

    /// <returns>Họ tên đầy đủ sau khi sửa.</returns>
    Task<string> RenameAsync(long userId, string? lastName, string firstName, CancellationToken cancellationToken);

    /// <summary>Khoá tài khoản và kết thúc mọi phiên.</summary>
    Task LockAsync(long userId, CancellationToken cancellationToken);

    Task UnlockAsync(long userId, CancellationToken cancellationToken);

    /// <summary>Đặt lại mật khẩu và kết thúc mọi phiên (mục 9.3).</summary>
    Task ResetPasswordAsync(long userId, string newPassword, CancellationToken cancellationToken);

    Task EndAllOpenSessionsAsync(long userId, CancellationToken cancellationToken);
}

/// <summary>Tài khoản lúc khoá dòng.</summary>
public sealed record UserAccount(long Id, string Username, string FullName, UserRole Role, UserStatus Status);

public sealed record NewUserAccount(string Username, string? LastName, string FirstName, string Password, UserRole Role)
{
    // Record tự in mọi thuộc tính khi ToString; lỡ ghi vào log thì không lộ mật khẩu (mục 11.3)
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append(CultureInfo.InvariantCulture, $"Username = {Username}, LastName = {LastName}, FirstName = {FirstName}, Password = ***, Role = {Role}");
        return true;
    }
}
