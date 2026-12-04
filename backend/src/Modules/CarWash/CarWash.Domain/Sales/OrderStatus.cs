namespace CarWash.Domain.Sales;

/// <summary>Trạng thái đơn (mục 4.1). Chuyển trạng thái theo mục 4.3 thiết kế source base.</summary>
public enum OrderStatus
{
    Draft,
    Completed,
    Cancelled,
}
