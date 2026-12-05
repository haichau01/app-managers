using AppManagers.Shared.Auth.Application;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using IdentityPasswordHasher = Microsoft.AspNetCore.Identity.PasswordHasher<AppManagers.Shared.Auth.Domain.User>;

namespace AppManagers.Infrastructure.Security;

/// <summary>
/// PBKDF2 có muối riêng cho mỗi mật khẩu, theo PasswordHasher của ASP.NET Core (người dùng chọn 05/12/2026).
/// Mã băm có ghi phiên bản thuật toán và số vòng, nên sau này tăng độ khó vẫn đọc được mã băm cũ.
/// </summary>
internal sealed class PasswordHasher : IPasswordHasher
{
    // Mức OWASP khuyên cho PBKDF2-HMAC-SHA512 (mặc định của ASP.NET là 100.000); lộ bản sao lưu thì dò mật khẩu chậm hơn
    private const int IterationCount = 210_000;

    private static readonly IdentityPasswordHasher Hasher = new(
        Options.Create(new PasswordHasherOptions { IterationCount = IterationCount }));

    // Hàm băm của ASP.NET không dùng tới người dùng; truyền null để không phải tạo User giả
    public string Hash(string password) => Hasher.HashPassword(user: null!, password);

    public PasswordCheck Verify(string passwordHash, string password) =>
        Hasher.VerifyHashedPassword(user: null!, passwordHash, password) switch
        {
            PasswordVerificationResult.Success => PasswordCheck.Correct,

            // Mã băm cũ hơn (ít vòng hơn, thuật toán cũ): đúng mật khẩu, nên băm lại bằng mức hiện tại
            PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.CorrectButHashOutdated,
            _ => PasswordCheck.Wrong,
        };
}
