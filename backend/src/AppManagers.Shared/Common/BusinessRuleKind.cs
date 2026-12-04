namespace AppManagers.Shared.Common;

/// <summary>Loại lỗi nghiệp vụ; Host đổi thành mã HTTP, Domain và Application không biết HTTP (mục 1 thiết kế source base).</summary>
public enum BusinessRuleKind
{
    Invalid,
    Forbidden,
    NotFound,
    Conflict,
}
