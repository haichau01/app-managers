namespace CarWash.Domain.Sales;

/// <summary>Cách người dùng đã nhập giảm giá ở dòng đơn (mục 9.3, dong_don_hang.kieu_giam).</summary>
public enum LineDiscountType
{
    Amount,
    Percent,
    NewPrice,
}
