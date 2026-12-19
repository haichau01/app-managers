namespace CarWash.Domain.Sales;

/// <summary>Trạng thái đơn (mục 4.1). Bảng chuyển trạng thái ở <see cref="Order"/>.</summary>
public enum OrderStatus
{
    Draft,
    Completed,
    Cancelled,
}
