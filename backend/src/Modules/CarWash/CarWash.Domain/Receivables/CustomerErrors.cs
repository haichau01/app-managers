using AppManagers.Shared.Common;

namespace CarWash.Domain.Receivables;

/// <summary>Mã lỗi khách hàng (docs/design/glossary.md), câu báo theo M21.</summary>
public static class CustomerErrors
{
    public const string NotFoundCode = "CUSTOMER_NOT_FOUND";
    public const string DebtorNotIdentifiableCode = "DEBTOR_NOT_IDENTIFIABLE";
    public const string HasDebtCode = "CUSTOMER_HAS_DEBT";

    public static BusinessRuleException NotFound() =>
        new(BusinessRuleKind.NotFound, NotFoundCode, "Không có khách hàng này.");

    public static BusinessRuleException DebtorNotIdentifiable() =>
        new(
            BusinessRuleKind.Invalid,
            DebtorNotIdentifiableCode,
            "Khách được phép nợ phải có số điện thoại hoặc biển số, để tìm lại được.");

    public static BusinessRuleException HasDebt(long remainingDebt) =>
        new(
            BusinessRuleKind.Conflict,
            HasDebtCode,
            "Khách còn nợ. Thu hết nợ rồi mới ngừng dùng.",
            new Dictionary<string, object?> { [DebtErrors.RemainingDebtDetail] = remainingDebt });
}
