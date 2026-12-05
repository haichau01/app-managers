namespace CarWash.Domain.Sales;

/// <summary>Giảm giá cả đơn (mục 6.1 quy tắc 4): số đồng giữ nguyên khi giỏ đổi, hoặc phần trăm tính lại theo tổng thành tiền.</summary>
public abstract record OrderDiscount
{
    private protected OrderDiscount()
    {
    }

    public static OrderDiscount ByAmount(long amount) => new AmountOrderDiscount(amount);

    public static OrderDiscount ByPercent(decimal percent) => new PercentOrderDiscount(percent);
}

public sealed record AmountOrderDiscount(long Amount) : OrderDiscount;

public sealed record PercentOrderDiscount(decimal Percent) : OrderDiscount;
