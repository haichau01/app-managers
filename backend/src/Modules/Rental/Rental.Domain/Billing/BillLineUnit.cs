namespace Rental.Domain.Billing;

/// <summary>Số lượng của dòng hoá đơn đếm theo gì, là bản chụp cách tính lúc tạo (17.5 quy tắc 3).</summary>
public enum BillLineUnit
{
    /// <summary>Số ngày ở của tiền phòng; đơn giá là giá thuê cả tháng.</summary>
    Day,
    KilowattHour,
    CubicMeter,
    Person,
    Vehicle,
    Room,
}
