namespace AppManagers.Shared.Common;

/// <summary>Tên bắt buộc (tiệm, người dùng, thư mục...): bỏ khoảng trắng hai đầu, không trống, không quá độ dài cột.</summary>
public static class NameRules
{
    public const string InvalidNameCode = "INVALID_NAME";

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
}
