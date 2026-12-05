using System.Text;

namespace AppManagers.Shared.Auth.Application;

/// <summary>Mã phiên ngẫu nhiên trong cookie; cơ sở dữ liệu chỉ giữ mã băm (mục 9.3).</summary>
public interface ISessionTokens
{
    SessionToken Create();

    string Hash(string token);
}

/// <param name="Token">Gửi về máy trong cookie, không lưu ở máy chủ.</param>
/// <param name="Hash">Lưu ở user_sessions.token_hash.</param>
public sealed record SessionToken(string Token, string Hash)
{
    // Record tự in mọi thuộc tính khi ToString; lỡ ghi vào log thì không lộ mật khẩu, mã phiên (mục 11.3)
    // C# yêu cầu PrintMembers của record là hàm thường, không được static
#pragma warning disable CA1822
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Token = ***, Hash = ***");
        return true;
    }
#pragma warning restore CA1822
}
