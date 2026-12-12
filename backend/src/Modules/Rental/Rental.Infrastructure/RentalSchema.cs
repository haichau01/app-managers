namespace Rental.Infrastructure;

internal static class RentalSchema
{
    /// <summary>
    /// Mọi bảng phòng trọ khai schema này, để không trùng bảng cùng tên của rửa xe và tách module mang theo được (D2).
    /// </summary>
    public const string Name = "rental";
}
