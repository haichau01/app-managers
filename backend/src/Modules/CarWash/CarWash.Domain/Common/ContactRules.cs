using System.Text;
using AppManagers.Shared.Common;

namespace CarWash.Domain.Common;

/// <summary>
/// Biển số, số điện thoại của khách, dùng chung cho đơn hàng (M04) và danh sách khách (M21): cùng một cách chuẩn hoá
/// thì tìm khách theo số điện thoại, biển số mới khớp.
/// </summary>
public static class ContactRules
{
    public const int MaxLicensePlateLength = 15;
    public const int MinPhoneDigits = 9;
    public const int MaxPhoneDigits = 11;

    public const string InvalidPhoneCode = "INVALID_PHONE";
    public const string InvalidLicensePlateCode = "INVALID_LICENSE_PLATE";

    // Người dùng hay gõ "0909 123 456" hoặc "0909.123.456": bỏ các dấu ngăn này rồi mới đếm chữ số
    private static readonly char[] PhoneSeparators = [' ', '.', '-'];

    /// <summary>Biển số tự viết hoa, tối đa 15 ký tự (M04). Trống thì không có.</summary>
    public static string? OptionalLicensePlate(string? licensePlate)
    {
        var normalized = NameRules.Normalize(licensePlate).ToUpperInvariant();
        if (normalized.Length == 0)
        {
            return null;
        }

        if (normalized.Length > MaxLicensePlateLength)
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                InvalidLicensePlateCode,
                $"Biển số tối đa {MaxLicensePlateLength} ký tự.");
        }

        return normalized;
    }

    /// <summary>Số điện thoại 9–11 chữ số (M04, M21), lưu chỉ chữ số. Trống thì không có.</summary>
    public static string? OptionalPhone(string? phone)
    {
        var withoutSeparators = RemoveSeparators(NameRules.Normalize(phone));
        if (withoutSeparators.Length == 0)
        {
            return null;
        }

        if (withoutSeparators.Length < MinPhoneDigits
            || withoutSeparators.Length > MaxPhoneDigits
            || !withoutSeparators.All(char.IsAsciiDigit))
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                InvalidPhoneCode,
                $"Số điện thoại gồm {MinPhoneDigits}–{MaxPhoneDigits} chữ số.");
        }

        return withoutSeparators;
    }

    private static string RemoveSeparators(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text.Where(character => !PhoneSeparators.Contains(character)))
        {
            builder.Append(character);
        }

        return builder.ToString();
    }
}
