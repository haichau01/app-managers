namespace Rental.Domain.Billing;

/// <summary>Loại khoản của hoá đơn phòng (mục 17.9, dong_hoa_don_phong). Số tiền luôn không âm; Deduction thì trừ vào tổng.</summary>
public enum BillLineKind
{
    Rent,
    Electricity,
    Water,
    Service,
    Addition,
    Deduction,
}
