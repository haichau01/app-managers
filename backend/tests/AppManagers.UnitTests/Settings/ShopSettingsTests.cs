using AppManagers.Shared.Common;
using AppManagers.Shared.Settings.Domain;

namespace AppManagers.UnitTests.Settings;

/// <summary>Sửa thông tin tiệm ở M20: tên bắt buộc, địa chỉ và số điện thoại không bắt buộc (mục 9.3).</summary>
public sealed class ShopSettingsTests
{
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 5, 1, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = CreatedAt + TimeSpan.FromHours(1);

    [Fact]
    public void UpdateTrimsAllFields()
    {
        var shop = ShopSettings.Create("Rửa xe", CreatedAt);

        shop.Update("  Rửa xe Hải Châu ", " 12 Lê Lợi ", " +84 901.234-567 ", Now);

        Assert.Equal("Rửa xe Hải Châu", shop.Name);
        Assert.Equal("12 Lê Lợi", shop.Address);
        Assert.Equal("+84 901.234-567", shop.Phone);
        Assert.Equal(Now, shop.UpdatedAt);
    }

    [Fact]
    public void AddressWithSeparateAccentsIsStoredComposed()
    {
        var shop = ShopSettings.Create("Rửa xe", CreatedAt);
        // "ợ" gõ thành "o" kèm hai dấu rời, như vài bàn phím điện thoại gửi
        var decomposed = "12 Lê Lợi".Normalize(System.Text.NormalizationForm.FormD);

        shop.Update("Rửa xe", decomposed, null, Now);

        Assert.Equal("12 Lê Lợi".Normalize(System.Text.NormalizationForm.FormC), shop.Address);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankAddressAndPhoneAreStoredAsNull(string? blank)
    {
        var shop = ShopSettings.Create("Rửa xe", CreatedAt);
        shop.Update("Rửa xe", "12 Lê Lợi", "0901234567", Now);

        shop.Update("Rửa xe", blank, blank, Now);

        Assert.Null(shop.Address);
        Assert.Null(shop.Phone);
    }

    [Fact]
    public void BlankNameIsRejected()
    {
        var shop = ShopSettings.Create("Rửa xe", CreatedAt);

        var exception = Assert.Throws<BusinessRuleException>(() => shop.Update("  ", null, null, Now));

        Assert.Equal("INVALID_NAME", exception.Code);
    }

    [Fact]
    public void AddressLongerThan200CharactersIsRejected()
    {
        var shop = ShopSettings.Create("Rửa xe", CreatedAt);

        var exception = Assert.Throws<BusinessRuleException>(() => shop.Update("Rửa xe", new string('a', 201), null, Now));

        Assert.Equal("INVALID_ADDRESS", exception.Code);
    }

    [Theory]
    [InlineData("0901 abc 567")]
    [InlineData("0901/234/567")]
    [InlineData("012345678901234567890")]
    public void PhoneWithOtherCharactersOrLongerThan20IsRejected(string phone)
    {
        var shop = ShopSettings.Create("Rửa xe", CreatedAt);

        var exception = Assert.Throws<BusinessRuleException>(() => shop.Update("Rửa xe", null, phone, Now));

        Assert.Equal("INVALID_PHONE", exception.Code);
    }

    [Fact]
    public void RejectedUpdateChangesNothing()
    {
        var shop = ShopSettings.Create("Rửa xe", CreatedAt);

        Assert.Throws<BusinessRuleException>(() => shop.Update("Tên mới", "Địa chỉ mới", "số sai", Now));

        Assert.Equal("Rửa xe", shop.Name);
        Assert.Null(shop.Address);
        Assert.Equal(CreatedAt, shop.UpdatedAt);
    }
}
