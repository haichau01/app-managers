using System.Globalization;
using System.Text;

namespace AppManagers.Shared.Common;

/// <summary>
/// Tên để tìm không dấu: viết thường, bỏ dấu, "đ" thành "d" (mục 9.3, ten_khong_dau; F10: tìm "nhot" ra "Nhớt").
/// </summary>
public static class DiacriticsRemover
{
    public static string ToUnaccentedLowercase(string text)
    {
        // Tách chữ và dấu (ớ thành o + dấu móc + dấu sắc), rồi bỏ phần dấu
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            builder.Append(character);
        }

        // "đ" là chữ riêng, không phải "d" có dấu, nên tách dấu không đổi được
        return builder
            .ToString()
            .Normalize(NormalizationForm.FormC)
            .Replace('đ', 'd')
            .Replace('Đ', 'D')
            .ToLowerInvariant();
    }
}
