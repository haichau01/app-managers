namespace CarWash.Domain.Sales;

/// <summary>
/// Bản sao hàng hoá và danh mục chép vào dòng hàng (6.1 quy tắc 11): tên, mã, danh mục, danh mục cha, giá vốn.
/// Đơn lưu tạm chép lúc lưu để đủ cột bắt buộc; hoàn tất thì chép lại theo lúc hoàn tất.
/// </summary>
public sealed record SoldProduct(
    long ProductId,
    string ProductCode,
    string ProductName,
    string? Unit,
    long CategoryId,
    string CategoryName,
    long? ParentCategoryId,
    string? ParentCategoryName,
    decimal UnitCostPrice);
