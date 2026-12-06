using CarWash.Domain.Catalog;

namespace CarWash.Domain.Inventory;

/// <summary>
/// Một dòng người dùng nhập ở M24. Sản phẩm đã khoá. Kiểm kho, tồn ban đầu có tồn sổ app đang thấy để biết tồn đổi trong lúc
/// kiểm; nhập hàng để trống.
/// </summary>
public sealed record StockLine(Product Product, decimal Quantity, long UnitPrice, decimal? SeenBookQuantity);
