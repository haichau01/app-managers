using System.Globalization;
using System.Text;

namespace AppManagers.Shared.Auth.Application;

/// <param name="SessionToken">Mã phiên gốc, chỉ để đặt vào cookie.</param>
public sealed record LoginResult(string SessionToken, SignedInUser User)
{
    // Record tự in mọi thuộc tính khi ToString; lỡ ghi vào log thì không lộ mật khẩu, mã phiên (mục 11.3)
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append(CultureInfo.InvariantCulture, $"SessionToken = ***, User = {User}");
        return true;
    }
}
