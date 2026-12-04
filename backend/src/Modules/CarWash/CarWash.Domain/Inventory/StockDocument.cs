using CarWash.Domain.Common;

namespace CarWash.Domain.Inventory;

/// <summary>Phiếu kho: nhập, kiểm kho, tồn ban đầu (mục 9.3, phieu_kho).</summary>
public sealed class StockDocument
{
    private StockDocument()
    {
    }

    public long Id { get; private set; }

    public string Code { get; private set; } = null!;

    public StockDocumentKind Kind { get; private set; }

    public string? SupplierName { get; private set; }

    public string? Note { get; private set; }

    public long TotalAmount { get; private set; }

    public long? FundId { get; private set; }

    public DocumentStatus Status { get; private set; }

    public string? CancelReason { get; private set; }

    public long? CancelledById { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public long CreatedById { get; private set; }

    public string IdempotencyKey { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
