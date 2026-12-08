using System.Text;

namespace AppManagers.Shared.Common;

/// <summary>
/// Tên (tiệm, người dùng, danh mục...): bỏ khoảng trắng hai đầu, đưa về dạng chữ tổ hợp sẵn (NFC), không quá độ dài cột.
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
        var normalized = Normalize(name);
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

    /// <summary>
    /// Chuẩn hoá chữ người dùng gõ, dùng cho cả chữ không phải tên (địa chỉ, đơn vị) có mã lỗi riêng.
    /// Bàn phím điện thoại có thể gửi "ớ" là một ký tự hoặc "o" kèm dấu rời. Cùng một dạng thì so trùng đúng
    /// và độ dài đếm theo chữ người dùng thấy.
    /// </summary>
    public static string Normalize(string? text) => (text ?? string.Empty).Trim().Normalize(NormalizationForm.FormC);
}
