namespace Rental.Domain.Common;

/// <summary>Giá của khu, phòng, phí: số đồng nguyên, cùng mức tối đa với giá bán của rửa xe (mục 5.2).</summary>
public static class PriceRules
{
    public const long MaxPrice = 999_999_999;

    /// <param name="price">Null khi người dùng để trống ô.</param>
    internal static long RequirePrice(long? price, string errorCode, string fieldDescription) =>
        price is >= 0 and <= MaxPrice
            ? price.Value
            : throw RentalErrors.Invalid(errorCode, $"{fieldDescription} phải từ 0 đến 999.999.999đ.");
}
