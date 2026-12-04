using AppManagers.Shared.Auth.Application;
using IdentityPasswordHasher = Microsoft.AspNetCore.Identity.PasswordHasher<AppManagers.Shared.Auth.Domain.User>;

namespace AppManagers.Infrastructure.Security;

/// <summary>
/// PBKDF2 có muối riêng cho mỗi mật khẩu, theo PasswordHasher của ASP.NET Core (người dùng chọn 05/12/2026).
/// Mã băm có ghi phiên bản thuật toán, nên sau này tăng độ khó vẫn đọc được mã băm cũ.
/// </summary>
internal sealed class PasswordHasher : IPasswordHasher
{
    private static readonly IdentityPasswordHasher Hasher = new();

    // Hàm băm của ASP.NET không dùng tới người dùng; truyền null để không phải tạo User giả
    public string Hash(string password) => Hasher.HashPassword(user: null!, password);
}
