using CarWash.Application.Catalog;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using CarWash.Domain.Sales;

namespace CarWash.Application.Sales;

/// <summary>Hàng hoá của các dòng đơn, kèm bản sao danh mục để chép vào dòng hàng (6.1 quy tắc 11).</summary>
public sealed class SoldProducts(IProductRepository products, ICategoryRepository categories)
{
    /// <summary>Gọi sau khi đã khoá các hàng hoá. Hàng hoá không có thì báo lỗi.</summary>
    public async Task<IReadOnlyDictionary<long, (Product Product, SoldProduct Snapshot)>> LoadAsync(
        BusinessLine businessLine,
        IReadOnlyCollection<long> productIds,
        CancellationToken cancellationToken)
    {
        var loaded = await products.ListByIdsAsync(productIds, cancellationToken);
        if (loaded.Count != productIds.Distinct().Count())
        {
            throw ProductErrors.NotFound();
        }

        var categoriesById = (await categories.ListAsync(businessLine, cancellationToken)).ToDictionary(category => category.Id);
        return loaded.ToDictionary(product => product.Id, product => (product, Snapshot(product, categoriesById)));
    }

    private static SoldProduct Snapshot(Product product, Dictionary<long, Category> categoriesById)
    {
        var category = categoriesById[product.CategoryId];
        var parent = category.ParentId is { } parentId ? categoriesById[parentId] : null;
        return new SoldProduct(
            product.Id,
            product.Code,
            product.Name,
            product.Unit,
            category.Id,
            category.Name,
            parent?.Id,
            parent?.Name,
            product.CostPrice);
    }
}
