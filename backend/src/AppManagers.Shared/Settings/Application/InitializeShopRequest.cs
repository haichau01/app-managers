using System.Globalization;
using System.Text;

namespace AppManagers.Shared.Settings.Application;

public sealed record InitializeShopRequest(
    string ShopName,
    string OwnerUsername,
    string? OwnerLastName,
    string OwnerFirstName,
    string OwnerPassword)
{
    // Record tự in mọi thuộc tính khi ToString; lỡ ghi request vào log thì không lộ mật khẩu (mục 11.3)
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append(CultureInfo.InvariantCulture, $"ShopName = {ShopName}, OwnerUsername = {OwnerUsername}, OwnerLastName = {OwnerLastName}, OwnerFirstName = {OwnerFirstName}, OwnerPassword = ***");
        return true;
    }
}
