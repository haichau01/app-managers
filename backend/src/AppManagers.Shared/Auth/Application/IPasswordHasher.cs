namespace AppManagers.Shared.Auth.Application;

/// <summary>Băm mật khẩu trước khi lưu; không lưu, không ghi log mật khẩu gốc (mục 16.2).</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    PasswordCheck Verify(string passwordHash, string password);
}
