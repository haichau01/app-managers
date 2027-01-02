using AppManagers.Shared.Common;
using AppManagers.Shared.Trash;

namespace Rental.Domain.Trash;

/// <summary>Loại mục xoá được trong một khu (PF26). Cả khu có Thùng rác riêng (PF25).</summary>
public enum RentalTrashKind
{
    Room,
    Tenant,
    Bill,
    FundEntry,
    Fund,
    ServiceFee,
}

public sealed class RentalTrashEntry : TrashEntry
{
    private RentalTrashEntry()
    {
    }

    public RentalTrashEntry(long propertyId, RentalTrashKind kind, long entityId, string name, long deletedById, DateTimeOffset now)
        : base(entityId, name, deletedById, now)
    {
        PropertyId = propertyId;
        Kind = kind;
    }

    public long PropertyId { get; private set; }

    public RentalTrashKind Kind { get; private set; }
}

public sealed class RentalPurgedRow : PurgedRow
{
    private RentalPurgedRow()
    {
    }
}
