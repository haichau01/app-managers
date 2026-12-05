using AppManagers.Shared.Settings.Application;

namespace AppManagers.UnitTests.Settings;

public sealed class InitializeShopRequestTests
{
    // Lỡ ghi request vào log thì không lộ mật khẩu (mục 11.3)
    [Fact]
    public void ToStringHidesThePassword()
    {
        var request = new InitializeShopRequest("Rửa xe Hải Châu", "chutiem", "Nguyễn Văn", "Lan", "mat-khau-chu-tiem");

        var text = request.ToString();

        Assert.Contains("chutiem", text, StringComparison.Ordinal);
        Assert.DoesNotContain("mat-khau-chu-tiem", text, StringComparison.Ordinal);
    }
}
