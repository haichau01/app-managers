namespace AppManagers.Shared.Common;

/// <summary>Tên (tiệm, người dùng, thư mục...): bỏ khoảng trắng hai đầu, không quá độ dài cột.</summary>
public static class NameRules
{
    public const string InvalidNameCode = "INVALID_NAME";

    /// <summary>Tên bắt buộc: không được trống.</summary>
    public static string RequireName(string name, int maxLength, string fieldDescription)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0 || trimmed.Length > maxLength)
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                InvalidNameCode,
                $"{fieldDescription} không được trống và tối đa {maxLength} ký tự.");
        }

        return trimmed;
    }

    /// <summary>Tên không bắt buộc: trống hoặc chỉ có khoảng trắng thì trả về null, để cơ sở dữ liệu lưu NULL.</summary>
    public static string? OptionalName(string? name, int maxLength, string fieldDescription)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return null;
        }

        if (trimmed.Length > maxLength)
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                InvalidNameCode,
                $"{fieldDescription} tối đa {maxLength} ký tự.");
        }

        return trimmed;
    }
}
