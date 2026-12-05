using System.Text;

namespace AppManagers.Shared.Common;

/// <summary>
/// Tên (tiệm, người dùng, thư mục...): bỏ khoảng trắng hai đầu, đưa về dạng chữ tổ hợp sẵn (NFC), không quá độ dài cột.
/// </summary>
public static class NameRules
{
    public const string InvalidNameCode = "INVALID_NAME";

    /// <summary>Tên bắt buộc: không được trống.</summary>
    public static string RequireName(string name, int maxLength, string fieldDescription)
    {
        var normalized = Normalize(name);
        if (normalized.Length == 0 || normalized.Length > maxLength)
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                InvalidNameCode,
                $"{fieldDescription} không được trống và tối đa {maxLength} ký tự.");
        }

        return normalized;
    }

    /// <summary>Tên không bắt buộc: trống hoặc chỉ có khoảng trắng thì trả về null, để cơ sở dữ liệu lưu NULL.</summary>
    public static string? OptionalName(string? name, int maxLength, string fieldDescription)
    {
        var normalized = Normalize(name ?? string.Empty);
        if (normalized.Length == 0)
        {
            return null;
        }

        if (normalized.Length > maxLength)
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                InvalidNameCode,
                $"{fieldDescription} tối đa {maxLength} ký tự.");
        }

        return normalized;
    }

    // Bàn phím điện thoại có thể gửi "ớ" là một ký tự hoặc "o" kèm dấu rời. Cùng một dạng thì so trùng tên đúng
    // và độ dài đếm theo chữ người dùng thấy
    private static string Normalize(string name) => name.Trim().Normalize(NormalizationForm.FormC);
}
