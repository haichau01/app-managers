using AppManagers.Shared.Abstractions;
using CarWash.Domain.Catalog;

namespace CarWash.Application.Catalog;

/// <summary>
/// Mục 9.5: 8 danh mục cha và hàng hoá mẫu. Giá suy ra từ ảnh 11, chủ tiệm phải kiểm tra trước khi dùng thật.
/// </summary>
public sealed class CatalogInitialDataSeeder(
    ICategoryRepository categories,
    IProductRepository products,
    ICodeGenerator codeGenerator,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IInitialDataSeeder
{
    private const string CarWashCategory = "Rửa xe";
    private const string OilCategory = "Nhớt";
    private const string CoolantCategory = "Nước mát";
    private const string OtherServicesCategory = "Dịch vụ khác";

    private const string PerWash = "lần";
    private const string PerLiter = "lít";

    // Theo đúng thứ tự trên menu
    private static readonly string[] CategoryNames =
        [CarWashCategory, "Vá vỏ", "Nước hoa", "Phụ tùng", OilCategory, "Mỡ", CoolantCategory, OtherServicesCategory];

    private static readonly SampleProduct[] SampleProducts =
    [
        new(CarWashCategory, "Trọn gói 4", 80_000, PerWash),
        new(CarWashCategory, "Trọn gói 4 Taxi", 60_000, PerWash),
        new(CarWashCategory, "Trọn gói 5 chỗ", 90_000, PerWash),
        new(CarWashCategory, "Trọn gói 7", 100_000, PerWash),
        new(CarWashCategory, "Trọn gói 7 Taxi", 70_000, PerWash),
        new(CarWashCategory, "Trọn gói 16", 120_000, PerWash),
        new(CarWashCategory, "Trọn gói 18 chỗ", 130_000, PerWash),
        new(CarWashCategory, "Trọn gói 29-35", 160_000, PerWash),
        new(CarWashCategory, "Trọn gói 39", 170_000, PerWash),
        new(CarWashCategory, "Trọn gói 45-47", 200_000, PerWash),
        new(CarWashCategory, "Rửa ngoài 45-47", 120_000, PerWash),
        new(CarWashCategory, "Xe máy", 30_000, PerWash),
        new(CarWashCategory, "Xịt gầm", 80_000, PerWash),
        // Chủ tiệm nhập giá: chưa có giá thì để Ngừng bán đến khi có giá
        new(OilCategory, "Nhớt (lít)", SalePrice: null, PerLiter, AllowsFractionalQuantity: true),
        new(CoolantCategory, "Nước kính", SalePrice: null, PerLiter, AllowsFractionalQuantity: true),
        // Giá gợi ý, người bán nhập giá thật khi bán
        new(OtherServicesCategory, "Công việc phát sinh", 10_000, PerWash, RequiresPriceAtSale: true),
    ];

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var categoryIds = await AddCategoriesAsync(now, cancellationToken);

        var codes = await codeGenerator.IssueAsync([.. SampleProducts.Select(_ => Product.CodePrefix)], cancellationToken);
        for (var index = 0; index < SampleProducts.Length; index++)
        {
            products.Add(SampleProducts[index].ToProduct(codes[index], categoryIds[SampleProducts[index].CategoryName], now));
        }
    }

    private async Task<Dictionary<string, long>> AddCategoriesAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var added = CategoryNames
            .Select((name, index) => Category.CreateTopLevel(name, sortOrder: index + 1, now))
            .ToList();
        foreach (var category in added)
        {
            categories.Add(category);
        }

        // Lưu để có id danh mục cho hàng hoá
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return added.ToDictionary(category => category.Name, category => category.Id, StringComparer.Ordinal);
    }

    private sealed record SampleProduct(
        string CategoryName,
        string Name,
        long? SalePrice,
        string Unit,
        bool AllowsFractionalQuantity = false,
        bool RequiresPriceAtSale = false)
    {
        public Product ToProduct(string code, long categoryId, DateTimeOffset now)
        {
            var details = ProductDetails.Create(
                categoryId,
                Name,
                SalePrice ?? 0,
                discount: null,
                Unit,
                AllowsFractionalQuantity,
                RequiresPriceAtSale,
                costPrice: 0);
            return Product.Create(code, details, SalePrice.HasValue ? ProductStatus.OnSale : ProductStatus.Discontinued, now);
        }
    }
}
