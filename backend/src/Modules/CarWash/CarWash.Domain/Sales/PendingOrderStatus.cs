namespace CarWash.Domain.Sales;

/// <summary>Trạng thái đơn đồng bộ bị vướng (mục 4.10).</summary>
public enum PendingOrderStatus
{
    Waiting,
    Recorded,
    Discarded,
}
