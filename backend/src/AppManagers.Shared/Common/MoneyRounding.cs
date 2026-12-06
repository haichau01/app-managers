// File duy nhất được làm tròn decimal (mục 16.2, mục 4.1 thiết kế source base). Mọi chỗ khác gọi hàm ở đây,
// nên RS0030 (BannedSymbols.txt) và AM0002 (ép decimal sang số nguyên) chỉ tắt trong file này.
#pragma warning disable RS0030, AM0002

namespace AppManagers.Shared.Common;

/// <summary>Làm tròn tiền đến 1 đồng: từ 0,5 trở lên thì làm tròn lên (mục 6.1).</summary>
public static class MoneyRounding
{
    // Math.Round mặc định làm tròn 0,5 về số chẵn (2,5 thành 2), trái mục 6.1; nên luôn ghi rõ AwayFromZero
    public static long ToWholeDong(decimal amount) => (long)decimal.Round(amount, 0, MidpointRounding.AwayFromZero);

    /// <summary>Giá vốn một đơn vị giữ 4 số lẻ (mục 6.6 quy tắc 1, gia_von decimal(15,4)).</summary>
    public static decimal ToCostPrice(decimal costPrice) => decimal.Round(costPrice, 4, MidpointRounding.AwayFromZero);
}
