using AppManagers.Shared.Common;
using CarWash.Domain.Common;

namespace AppManagers.UnitTests.CarWash.Common;

public sealed class ContactRulesTests
{
    // M04: biển số tự viết hoa
    [Fact]
    public void LicensePlateIsUppercasedAndTrimmed() =>
        Assert.Equal("51A-000.00", ContactRules.OptionalLicensePlate("  51a-000.00 "));

    [Fact]
    public void EmptyLicensePlateIsNone() => Assert.Null(ContactRules.OptionalLicensePlate("   "));

    [Fact]
    public void LicensePlateLongerThan15CharactersIsRejected()
    {
        var error = Assert.Throws<BusinessRuleException>(() => ContactRules.OptionalLicensePlate(new string('A', 16)));

        Assert.Equal(ContactRules.InvalidLicensePlateCode, error.Code);
    }

    [Theory]
    [InlineData("0909 123 456", "0909123456")]
    [InlineData("0909.123.456", "0909123456")]
    [InlineData("090-912-3456", "0909123456")]
    [InlineData("028123456", "028123456")]
    public void PhoneKeepsOnlyDigits(string typed, string stored) => Assert.Equal(stored, ContactRules.OptionalPhone(typed));

    // M04, M21: 9–11 chữ số
    [Theory]
    [InlineData("12345678")]
    [InlineData("123456789012")]
    [InlineData("0909abc456")]
    [InlineData("+84909123456")]
    public void PhoneOutside9To11DigitsIsRejected(string typed)
    {
        var error = Assert.Throws<BusinessRuleException>(() => ContactRules.OptionalPhone(typed));

        Assert.Equal(ContactRules.InvalidPhoneCode, error.Code);
    }

    [Fact]
    public void EmptyPhoneIsNone() => Assert.Null(ContactRules.OptionalPhone(""));
}
