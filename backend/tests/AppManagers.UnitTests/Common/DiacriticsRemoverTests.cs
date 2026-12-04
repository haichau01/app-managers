using AppManagers.Shared.Common;

namespace AppManagers.UnitTests.Common;

public sealed class DiacriticsRemoverTests
{
    [Theory]
    [InlineData("Nhớt", "nhot")]
    [InlineData("Rửa xe máy", "rua xe may")]
    [InlineData("Đồ đạc", "do dac")]
    [InlineData("NƯỚC KÍNH", "nuoc kinh")]
    [InlineData("Trọn gói 29-35", "tron goi 29-35")]
    public void RemovesVietnameseDiacriticsAndLowercases(string name, string expected)
    {
        Assert.Equal(expected, DiacriticsRemover.ToUnaccentedLowercase(name));
    }

    // Chữ tổ hợp sẵn (NFC) và chữ ghép dấu rời (NFD) phải ra cùng kết quả, vì bàn phím điện thoại có thể gửi cả hai
    [Fact]
    public void TreatsComposedAndDecomposedTextTheSame()
    {
        var composed = "Nhớt".Normalize(System.Text.NormalizationForm.FormC);
        var decomposed = "Nhớt".Normalize(System.Text.NormalizationForm.FormD);

        Assert.Equal(DiacriticsRemover.ToUnaccentedLowercase(composed), DiacriticsRemover.ToUnaccentedLowercase(decomposed));
    }
}
