using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using AppManagers.Shared.Auth.Application;

namespace AppManagers.Infrastructure.Security;

internal sealed class SessionTokens : ISessionTokens
{
    // 256 bit ngẫu nhiên: không đoán được, nên chỉ cần SHA-256 một lần, không cần băm chậm như mật khẩu
    private const int TokenByteCount = 32;

    public SessionToken Create()
    {
        // Base64Url để đặt thẳng vào cookie, không có ký tự phải mã hoá
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenByteCount));
        return new SessionToken(token, Hash(token));
    }

    /// <summary>64 ký tự hex thường, vừa cột token_hash (mục 9.3, chuỗi 64).</summary>
    public string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
