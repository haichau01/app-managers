using AppManagers.Shared.Common;

namespace CarWash.Domain.Common;

/// <summary>Lý do huỷ phiếu: phiếu quỹ, phiếu thu nợ, phiếu kho (mục 9.3, ly_do_huy 200 ký tự). Hoá đơn có quy tắc riêng ở M09.</summary>
public static class CancelReasons
{
    public const string InvalidCode = "INVALID_CANCEL_REASON";
    public const int MaxLength = 200;

    /// <summary>Bắt buộc, 1–200 ký tự sau khi cắt khoảng trắng.</summary>
    public static string RequireForDocument(string reason)
    {
        var normalized = NameRules.Normalize(reason);
        if (normalized.Length == 0 || normalized.Length > MaxLength)
        {
            throw new BusinessRuleException(BusinessRuleKind.Invalid, InvalidCode, $"Lý do huỷ từ 1 đến {MaxLength} ký tự.");
        }

        return normalized;
    }
}
