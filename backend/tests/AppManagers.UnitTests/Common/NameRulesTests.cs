using System.Text;
using AppManagers.Shared.Common;

namespace AppManagers.UnitTests.Common;

public sealed class NameRulesTests
{
    [Fact]
    public void RequiredNameIsStoredInComposedForm()
    {
        var decomposed = "Nhớt".Normalize(NormalizationForm.FormD);

        var name = NameRules.RequireName(decomposed, maxLength: 50, "Tên danh mục");

        Assert.Equal("Nhớt".Normalize(NormalizationForm.FormC), name);
    }

    [Fact]
    public void OptionalNameIsStoredInComposedForm()
    {
        var decomposed = "Nguyễn".Normalize(NormalizationForm.FormD);

        var name = NameRules.OptionalName(decomposed, maxLength: 50, "Họ");

        Assert.Equal("Nguyễn".Normalize(NormalizationForm.FormC), name);
    }

    // "ễ" gõ bằng dấu rời là 3 ký tự; vẫn chỉ tính là 1 chữ khi so với độ dài tối đa
    [Fact]
    public void LengthIsCountedAfterComposing()
    {
        var fiveLettersDecomposed = "Nguyễ".Normalize(NormalizationForm.FormD);
        Assert.True(fiveLettersDecomposed.Length > 5);

        var name = NameRules.RequireName(fiveLettersDecomposed, maxLength: 5, "Tên");

        Assert.Equal(5, name.Length);
    }

    [Fact]
    public void BlankRequiredNameIsRejected()
    {
        var exception = Assert.Throws<BusinessRuleException>(() => NameRules.RequireName("   ", maxLength: 50, "Tên danh mục"));

        Assert.Equal(NameRules.InvalidNameCode, exception.Code);
    }
}
