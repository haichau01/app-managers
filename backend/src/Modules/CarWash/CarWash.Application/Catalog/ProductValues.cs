using System.Diagnostics;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;

namespace CarWash.Application.Catalog;

/// <summary>
/// Kiểu giảm như API gửi và nhận (từ vựng, phần "Giá trị enum"). CarWash.Api không tham chiếu Domain, nên kiểu vào
/// và ra của Application dùng chuỗi hằng thay cho enum (mục 1 thiết kế source base).
/// </summary>
public static class DiscountTypes
{
    public const string Amount = "AMOUNT";
    public const string Percent = "PERCENT";

    public static bool IsKnown(string discountType) => discountType is Amount or Percent;

    public static string? From(DiscountType? discountType) => discountType switch
    {
        null => null,
        DiscountType.Amount => Amount,
        DiscountType.Percent => Percent,
        _ => throw new UnreachableException($"Chưa có chuỗi cho kiểu giảm {discountType}."),
    };
}

/// <summary>Trạng thái hàng hoá như API gửi và nhận (từ vựng, phần "Giá trị enum").</summary>
public static class ProductStatuses
{
    public const string OnSale = "ON_SALE";
    public const string Discontinued = "DISCONTINUED";

    public static bool IsKnown(string status) => status is OnSale or Discontinued;

    internal static string From(ProductStatus status) => status switch
    {
        ProductStatus.OnSale => OnSale,
        ProductStatus.Discontinued => Discontinued,
        _ => throw new UnreachableException($"Chưa có chuỗi cho trạng thái {status}."),
    };

    internal static ProductStatus ToDomain(string status) => status switch
    {
        OnSale => ProductStatus.OnSale,
        Discontinued => ProductStatus.Discontinued,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Api phải kiểm tra trạng thái bằng IsKnown trước."),
    };
}
