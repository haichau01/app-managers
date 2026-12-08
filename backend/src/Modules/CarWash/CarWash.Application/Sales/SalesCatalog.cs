namespace CarWash.Application.Sales;

/// <summary>
/// Dữ liệu để bán ở M03 cho cả hai vai trò: danh mục đang hiện và hàng hoá đang bán. Không có giá vốn (NT20, mục 2.2).
/// </summary>
public sealed record SalesCatalog(IReadOnlyList<SalesCategory> Categories, IReadOnlyList<SalesProduct> Products);

/// <summary>Danh mục hiện ở M03: không ẩn, và danh mục cha cũng không ẩn (T33). Theo thứ tự tab.</summary>
public sealed record SalesCategory(long Id, long? ParentId, string Name, int SortOrder);

/// <summary>
/// Hàng hoá đang bán trong danh mục đang hiện. Kiểu giảm là <c>DiscountTypes</c> hoặc trống; giá sau giảm do máy chủ tính
/// (6.1 quy tắc 1) để M03 hiện "90.000đ (gốc 100.000đ)". Hàng theo dõi kho có số tồn (hàng khác để trống) để M03 ghi "Còn 24,5 lít", không có giá vốn.
/// </summary>
public sealed record SalesProduct(
    long Id,
    string Code,
    long CategoryId,
    string Name,
    string UnaccentedName,
    long SalePrice,
    string? DiscountType,
    long? DiscountAmount,
    decimal? DiscountPercent,
    long DiscountedPrice,
    string? Unit,
    bool AllowsFractionalQuantity,
    bool RequiresPriceAtSale,
    decimal? StockQuantity);

/// <summary>Hình thức và tài khoản đang dùng cho M06. Thu ngân chỉ thấy tên tài khoản, không thấy số dư (mục 2.2).</summary>
public sealed record PaymentOptions(IReadOnlyList<PaymentOption> PaymentMethods, IReadOnlyList<ReceivingAccount> Accounts);

/// <summary>Loại là <c>PaymentMethodKinds</c>. Tài khoản trống: chuyển khoản vào tài khoản mặc định (9.3).</summary>
public sealed record PaymentOption(long Id, string Name, string Kind, long? DefaultFundId);

public sealed record ReceivingAccount(long Id, string Name, bool IsDefault);
