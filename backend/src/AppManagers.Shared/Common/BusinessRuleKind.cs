namespace AppManagers.Shared.Common;

/// <summary>Loại lỗi nghiệp vụ; Host đổi thành mã HTTP, Domain và Application không biết HTTP.</summary>
public enum BusinessRuleKind
{
    Invalid,
    Forbidden,
    NotFound,
    Conflict,
}
