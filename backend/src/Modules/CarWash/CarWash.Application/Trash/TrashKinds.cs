using AppManagers.Shared.Trash;
using CarWash.Domain.Trash;

namespace CarWash.Application.Trash;

/// <summary>Loại mục ở API, chữ hoa theo từ vựng.</summary>
public static class TrashKinds
{
    private static readonly Dictionary<string, TrashKind> ByName = new(StringComparer.Ordinal)
    {
        ["INVOICE"] = TrashKind.Invoice,
        ["DRAFT_ORDER"] = TrashKind.DraftOrder,
        ["CUSTOMER"] = TrashKind.Customer,
        ["DEBT_RECEIPT"] = TrashKind.DebtReceipt,
        ["FUND_ENTRY"] = TrashKind.FundEntry,
        ["STOCK_DOCUMENT"] = TrashKind.StockDocument,
        ["PRODUCT"] = TrashKind.Product,
        ["CATEGORY"] = TrashKind.Category,
        ["FUND"] = TrashKind.Fund,
        ["PAYMENT_METHOD"] = TrashKind.PaymentMethod,
        ["EXPENSE_TYPE"] = TrashKind.ExpenseType,
    };

    public static TrashKind ToDomain(string? kind) =>
        kind is not null && ByName.TryGetValue(kind, out var found) ? found : throw TrashErrors.TargetNotFound();
}
