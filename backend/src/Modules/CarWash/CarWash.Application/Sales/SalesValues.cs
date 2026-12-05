using System.Diagnostics;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>Trạng thái đơn như API gửi (từ vựng, phần "Giá trị enum"). Api không tham chiếu Domain nên dùng chuỗi hằng.</summary>
public static class OrderStatuses
{
    public const string Draft = "DRAFT";
    public const string Completed = "COMPLETED";
    public const string Cancelled = "CANCELLED";

    public static string From(OrderStatus status) => status switch
    {
        OrderStatus.Draft => Draft,
        OrderStatus.Completed => Completed,
        OrderStatus.Cancelled => Cancelled,
        _ => throw new UnreachableException($"Chưa có chuỗi cho trạng thái {status}."),
    };
}

/// <summary>Cách nhập giảm giá dòng như API gửi và nhận (9.3, dong_don_hang.kieu_giam).</summary>
public static class LineDiscountTypes
{
    public const string Amount = "AMOUNT";
    public const string Percent = "PERCENT";
    public const string NewPrice = "NEW_PRICE";

    public static bool IsKnown(string type) => type is Amount or Percent or NewPrice;

    public static string? From(LineDiscountType? type) => type switch
    {
        null => null,
        LineDiscountType.Amount => Amount,
        LineDiscountType.Percent => Percent,
        LineDiscountType.NewPrice => NewPrice,
        _ => throw new UnreachableException($"Chưa có chuỗi cho kiểu giảm {type}."),
    };
}
