using AppManagers.Shared.Common;
using AppManagers.Shared.Trash;

namespace CarWash.Domain.Trash;

/// <summary>Loại mục xoá được (F54). Hoá đơn, phiếu, khách mất cùng mọi dữ liệu của nó; còn lại là mục dùng chung, chỉ mất chính nó.</summary>
public enum TrashKind
{
    Invoice,
    DraftOrder,
    Customer,
    DebtReceipt,
    FundEntry,
    StockDocument,
    Product,
    Category,
    Fund,
    PaymentMethod,
    ExpenseType,
}

public static class TrashKindRules
{
    /// <summary>Hoá đơn, phiếu: luôn là dữ liệu thật nên chỉ cấp cao nhất và quản trị xoá (bảng 2.2).</summary>
    public static bool IsDocument(this TrashKind kind) =>
        kind is TrashKind.Invoice or TrashKind.DraftOrder or TrashKind.DebtReceipt or TrashKind.FundEntry or TrashKind.StockDocument;
}

public sealed class CarWashTrashEntry : TrashEntry
{
    private CarWashTrashEntry()
    {
    }

    public CarWashTrashEntry(TrashKind kind, long entityId, string name, long deletedById, DateTimeOffset now)
        : base(entityId, name, deletedById, now) => Kind = kind;

    public TrashKind Kind { get; private set; }
}

public sealed class CarWashPurgedRow : PurgedRow
{
    private CarWashPurgedRow()
    {
    }
}
