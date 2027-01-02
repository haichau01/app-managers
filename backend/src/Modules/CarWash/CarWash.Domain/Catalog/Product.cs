using System.Diagnostics;
using AppManagers.Shared.Common;
using CarWash.Domain.Common;

namespace CarWash.Domain.Catalog;

/// <summary>Hàng hoá hoặc dịch vụ (mục 9.3, san_pham). Tồn và giá vốn của hàng đang theo dõi kho chỉ đổi qua Inventory.StockLedger.</summary>
public sealed class Product
{
    /// <summary>Loại mã trong bảng counters: SP000001 (F06).</summary>
    public const string CodePrefix = "SP";

    private Product()
    {
    }

    /// <summary>
    /// Hàng hoá mới, chưa có ảnh (P3), chưa theo dõi kho (giai đoạn 3, T15, T35).
    /// Tên không dấu tự tính từ tên (mục 9.3, ten_khong_dau).
    /// </summary>
    public static Product Create(string code, ProductDetails details, ProductStatus status, DateTimeOffset now)
    {
        var product = new Product
        {
            Code = code,
            Status = status,
            CreatedAt = now,
        };
        product.Apply(details, now);
        return product;
    }

    public long Id { get; private set; }

    public string Code { get; private set; } = null!;

    public long CategoryId { get; private set; }

    public string Name { get; private set; } = null!;

    public string UnaccentedName { get; private set; } = null!;

    public long SalePrice { get; private set; }

    public DiscountType? DiscountType { get; private set; }

    public long? DiscountAmount { get; private set; }

    public decimal? DiscountPercent { get; private set; }

    public string? Unit { get; private set; }

    public string? ImagePath { get; private set; }

    public bool AllowsFractionalQuantity { get; private set; }

    public bool RequiresPriceAtSale { get; private set; }

    public bool IsStockTracked { get; private set; }

    public DateTimeOffset? StockTrackedSince { get; private set; }

    public decimal StockQuantity { get; private set; }

    public decimal CostPrice { get; private set; }

    public ProductStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Lúc xoá mềm; null là chưa xoá (F06). Hàng vẫn nằm trong đơn, phiếu kho và báo cáo cũ.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    /// <summary>Giảm giá mặc định đọc từ ba cột discount_* (ràng buộc ck_products_discount_matches_type giữ chúng khớp nhau).</summary>
    public ProductDiscount? Discount => DiscountType switch
    {
        null => null,
        Common.DiscountType.Amount => ProductDiscount.ByAmount(DiscountAmount ?? throw MissingDiscountValue()),
        Common.DiscountType.Percent => ProductDiscount.ByPercent(DiscountPercent ?? throw MissingDiscountValue()),
        _ => throw new UnreachableException($"Chưa đọc được kiểu giảm {DiscountType}."),
    };

    public void Update(ProductDetails details, DateTimeOffset now) => Apply(details, now);

    public void Discontinue(DateTimeOffset now) => ChangeStatus(ProductStatus.Discontinued, now);

    public void Resume(DateTimeOffset now) => ChangeStatus(ProductStatus.OnSale, now);

    /// <summary>Xoá mềm hàng đã có lịch sử (F06). Ngừng bán luôn, nên mọi chỗ chỉ lấy hàng đang bán tự bỏ qua hàng này.</summary>
    public void SoftDelete(DateTimeOffset now)
    {
        if (IsStockTracked && StockQuantity != 0)
        {
            throw ProductErrors.StillInStock();
        }

        Status = ProductStatus.Discontinued;
        DeletedAt = now;
        UpdatedAt = now;
    }

    /// <summary>Bật theo dõi kho (F44). Mốc bật dùng để kiểm tra tồn ban đầu (mục 6.6 quy tắc 8).</summary>
    /// <remarks>Đang theo dõi thì không đổi gì, để bấm lại không dời mốc bật.</remarks>
    public void StartStockTracking(DateTimeOffset now)
    {
        if (IsStockTracked)
        {
            return;
        }

        IsStockTracked = true;
        StockTrackedSince = now;
        UpdatedAt = now;
    }

    /// <summary>M11: chỉ tắt được khi tồn bằng 0. Sau khi tắt, giá vốn lại do chủ tiệm tự nhập.</summary>
    public void StopStockTracking(DateTimeOffset now)
    {
        if (!IsStockTracked)
        {
            return;
        }

        if (StockQuantity != 0)
        {
            throw ProductErrors.StockNotEmpty();
        }

        IsStockTracked = false;
        StockTrackedSince = null;
        UpdatedAt = now;
    }

    /// <summary>
    /// Đang theo dõi kho liên tục từ lúc <paramref name="moment"/>. Huỷ hoá đơn, phiếu nhập của lần theo dõi trước không đổi tồn
    /// của lần theo dõi mới (mục 6.6 quy tắc 4, 7).
    /// </summary>
    public bool TracksStockSince(DateTimeOffset moment) => IsStockTracked && StockTrackedSince <= moment;

    /// <summary>Chỉ Inventory.StockLedger gọi, kèm một biến động kho.</summary>
    internal void ApplyStock(decimal stockQuantity, decimal costPrice, DateTimeOffset now)
    {
        StockQuantity = stockQuantity;
        CostPrice = costPrice;
        UpdatedAt = now;

        // Huỷ hoá đơn cũ, đơn ngoại tuyến gửi muộn làm tồn khác 0: hiện lại hàng (ngừng bán) để còn kiểm kho được (F06)
        if (stockQuantity != 0)
        {
            DeletedAt = null;
        }
    }

    private void Apply(ProductDetails details, DateTimeOffset now)
    {
        CategoryId = details.CategoryId;
        Name = details.Name;
        UnaccentedName = DiacriticsRemover.ToUnaccentedLowercase(details.Name);
        SalePrice = details.SalePrice;
        (DiscountType, DiscountAmount, DiscountPercent) = details.Discount switch
        {
            null => ((DiscountType?)null, (long?)null, (decimal?)null),
            AmountDiscount amount => (Common.DiscountType.Amount, amount.Amount, null),
            PercentDiscount percent => (Common.DiscountType.Percent, null, percent.Percent),
            _ => throw new UnreachableException($"Chưa lưu được kiểu giảm {details.Discount.GetType().Name}."),
        };
        Unit = details.Unit;
        AllowsFractionalQuantity = details.AllowsFractionalQuantity;
        RequiresPriceAtSale = details.RequiresPriceAtSale;
        // Hàng theo dõi kho tự tính giá vốn từ phiếu nhập (mục 6.6), form không ghi đè
        if (!IsStockTracked)
        {
            CostPrice = details.CostPrice;
        }

        UpdatedAt = now;
    }

    private void ChangeStatus(ProductStatus status, DateTimeOffset now)
    {
        Status = status;
        UpdatedAt = now;
    }

    private static InvalidOperationException MissingDiscountValue() =>
        new("Hàng hoá có kiểu giảm nhưng thiếu mức giảm; ràng buộc cơ sở dữ liệu lẽ ra đã chặn.");
}
