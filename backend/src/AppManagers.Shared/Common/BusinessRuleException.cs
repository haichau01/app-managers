namespace AppManagers.Shared.Common;

/// <summary>
/// Vi phạm quy tắc nghiệp vụ. Ném lỗi nghĩa là không lưu gì (mục 1 thiết kế source base, "Lỗi nghiệp vụ").
/// Mã lỗi theo phần "Mã lỗi nghiệp vụ" của từ vựng. Dữ liệu kèm không chứa thông tin khách.
/// </summary>
public sealed class BusinessRuleException : Exception
{
    public BusinessRuleException(BusinessRuleKind kind, string code, string message, IReadOnlyDictionary<string, object?>? details = null)
        : base(message)
    {
        Kind = kind;
        Code = code;
        Details = details ?? new Dictionary<string, object?>();
    }

    public BusinessRuleKind Kind { get; }

    public string Code { get; }

    public IReadOnlyDictionary<string, object?> Details { get; }
}
