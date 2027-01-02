using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Records;
using CarWash.Application.Abstractions;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;

namespace CarWash.Application.Catalog;

/// <summary>Chủ tiệm quản lý hàng hoá, dịch vụ ở M11 (F05, F06, F07, F08).</summary>
public sealed class ProductAdministrationService(
    IUnitOfWork unitOfWork,
    CategoryTreeLock treeLock,
    IProductRepository products,
    ICatalogQueries catalogQueries,
    ICarWashRowLocks carWashLocks,
    ICodeGenerator codeGenerator,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public async Task<IReadOnlyList<ProductSummary>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await products.ListAsync(CurrentBusinessLine, cancellationToken);
        var idsWithSales = await catalogQueries.ListProductIdsWithSalesAsync(CurrentBusinessLine, cancellationToken);
        return [.. all.Select(product => ProductSummary.From(product, idsWithSales.Contains(product.Id)))];
    }

    public async Task<ProductSummary> GetAsync(long productId, CancellationToken cancellationToken)
    {
        var product = await products.FindAsync(productId, cancellationToken) ?? throw ProductErrors.NotFound();
        return ProductSummary.From(product, await catalogQueries.ProductHasSalesAsync(productId, cancellationToken));
    }

    /// <summary>Mã SP000001 lấy từ bảng counters trong cùng transaction (mục 16.2).</summary>
    /// <param name="status">Một giá trị của <see cref="ProductStatuses"/>, Api đã kiểm tra.</param>
    public Task<CreatedProduct> CreateAsync(ProductInput input, string status, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var details = input.ToDetails();
                var tree = await treeLock.LockAsync(CurrentBusinessLine, transactionToken);
                var category = tree.Get(details.CategoryId);

                // Bậc 8: cấp mã sau mọi khoá khác
                var codes = await codeGenerator.IssueAsync([Product.CodePrefix], transactionToken);
                var product = Product.Create(codes[0], details, ProductStatuses.ToDomain(status), timeProvider.GetUtcNow());
                products.Add(product);

                // Lưu để có id ghi vào nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                auditLogger.Log(ProductAudit.CreateAction, ProductAudit.ProductsTable, product.Id, null, AuditSnapshot.Of(product, category.Name));
                return new CreatedProduct(product.Id, product.Code);
            },
            cancellationToken);

    /// <summary>Sửa các ô của form; trạng thái đổi bằng <see cref="DiscontinueAsync"/>, <see cref="ResumeAsync"/>. Đổi giá không đụng đơn cũ (B9).</summary>
    public Task UpdateAsync(long productId, ProductInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var details = input.ToDetails();
                var tree = await treeLock.LockAsync(CurrentBusinessLine, transactionToken);
                var newCategory = tree.Get(details.CategoryId);
                var product = await LockProductAsync(productId, transactionToken);
                var before = AuditSnapshot.Of(product, tree.Get(product.CategoryId).Name);

                product.Update(details, timeProvider.GetUtcNow());

                LogChanges(product.Id, before, AuditSnapshot.Of(product, newCategory.Name));
            },
            cancellationToken);

    public Task DiscontinueAsync(long productId, CancellationToken cancellationToken) =>
        ChangeStatusAsync(productId, (product, now) => product.Discontinue(now), cancellationToken);

    public Task ResumeAsync(long productId, CancellationToken cancellationToken) =>
        ChangeStatusAsync(productId, (product, now) => product.Resume(now), cancellationToken);

    /// <summary>M11: bật theo dõi kho; tồn ban đầu nhập ở M24 (mục 6.6 quy tắc 8).</summary>
    public Task StartStockTrackingAsync(long productId, CancellationToken cancellationToken) =>
        ChangeStockTrackingAsync(productId, (product, now) => product.StartStockTracking(now), cancellationToken);

    /// <summary>M11: chỉ tắt được khi tồn bằng 0.</summary>
    public Task StopStockTrackingAsync(long productId, CancellationToken cancellationToken) =>
        ChangeStockTrackingAsync(productId, (product, now) => product.StopStockTracking(now), cancellationToken);

    /// <summary>
    /// F06: xoá hẳn hàng chưa có lịch sử. Đã có trong đơn hoặc phiếu kho thì ngừng bán hoặc xoá mềm. Khoá dòng rồi mới kiểm tra, để không xoá mất hàng hoá vừa được
    /// thêm vào đơn (giai đoạn 2: thêm dòng đơn cũng khoá hàng hoá).
    /// </summary>
    public Task DeleteAsync(long productId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var product = await LockProductAsync(productId, transactionToken);
                if (await catalogQueries.ProductHasSalesAsync(productId, transactionToken))
                {
                    throw ProductErrors.HasSales();
                }

                products.Remove(product);
                auditLogger.Log(ProductAudit.DeleteAction, ProductAudit.ProductsTable, product.Id, new { product.Code, product.Name }, null);
            },
            cancellationToken);

    /// <summary>F06: xoá mềm hàng đã có lịch sử, chỉ cấp cao nhất và quản trị. Chưa có lịch sử thì dùng <see cref="DeleteAsync"/>.</summary>
    public Task SoftDeleteAsync(long productId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var product = await LockProductAsync(productId, transactionToken);
                product.SoftDelete(timeProvider.GetUtcNow());
                auditLogger.Log(ProductAudit.DeleteAction, ProductAudit.ProductsTable, product.Id, new { product.Code, product.Name }, null);
            },
            cancellationToken);

    private Task ChangeStatusAsync(long productId, Action<Product, DateTimeOffset> change, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var product = await LockProductAsync(productId, transactionToken);
                var oldStatus = product.Status;

                change(product, timeProvider.GetUtcNow());

                // Bấm lại khi máy khác đã đổi trước: không có gì đổi thì không ghi nhật ký
                if (product.Status != oldStatus)
                {
                    auditLogger.Log(ProductAudit.UpdateAction, ProductAudit.ProductsTable, product.Id, new { Status = oldStatus }, new { product.Status });
                }
            },
            cancellationToken);

    private Task ChangeStockTrackingAsync(long productId, Action<Product, DateTimeOffset> change, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var product = await LockProductAsync(productId, transactionToken);
                var wasTracked = product.IsStockTracked;

                change(product, timeProvider.GetUtcNow());

                if (product.IsStockTracked != wasTracked)
                {
                    auditLogger.Log(
                        ProductAudit.UpdateAction,
                        ProductAudit.ProductsTable,
                        product.Id,
                        new { IsStockTracked = wasTracked },
                        new { product.IsStockTracked });
                }
            },
            cancellationToken);

    // Sửa hàng hoá khoá dòng để không chạy đua với lần bán
    private async Task<Product> LockProductAsync(long productId, CancellationToken transactionToken)
    {
        await carWashLocks.LockProductsAsync([productId], transactionToken);
        return await products.FindForChangeAsync(productId, transactionToken) ?? throw ProductErrors.NotFound();
    }

    // Nhật ký ghi trước và sau chỉ các trường đổi
    private void LogChanges(long productId, AuditSnapshot before, AuditSnapshot after)
    {
        var changes = new AuditChanges()
            .Compare("name", before.Name, after.Name)
            .Compare("categoryId", before.CategoryId, after.CategoryId)
            .Compare("categoryName", before.CategoryName, after.CategoryName)
            .Compare("salePrice", before.SalePrice, after.SalePrice)
            .Compare("discountType", before.DiscountType, after.DiscountType)
            .Compare("discountAmount", before.DiscountAmount, after.DiscountAmount)
            .Compare("discountPercent", before.DiscountPercent, after.DiscountPercent)
            .Compare("unit", before.Unit, after.Unit)
            .Compare("allowsFractionalQuantity", before.AllowsFractionalQuantity, after.AllowsFractionalQuantity)
            .Compare("requiresPriceAtSale", before.RequiresPriceAtSale, after.RequiresPriceAtSale)
            .Compare("costPrice", before.CostPrice, after.CostPrice);
        if (!changes.IsEmpty)
        {
            auditLogger.Log(ProductAudit.UpdateAction, ProductAudit.ProductsTable, productId, changes.OldValues, changes.NewValues);
        }
    }

    // Nhật ký ghi cả tên danh mục để màn nhật ký đọc được; id giữ để tra cứu khi tên đã đổi
    private sealed record AuditSnapshot(
        string Code,
        string Name,
        long CategoryId,
        string CategoryName,
        long SalePrice,
        DiscountType? DiscountType,
        long? DiscountAmount,
        decimal? DiscountPercent,
        string? Unit,
        bool AllowsFractionalQuantity,
        bool RequiresPriceAtSale,
        decimal CostPrice,
        ProductStatus Status)
    {
        public static AuditSnapshot Of(Product product, string categoryName) => new(
            product.Code,
            product.Name,
            product.CategoryId,
            categoryName,
            product.SalePrice,
            product.DiscountType,
            product.DiscountAmount,
            product.DiscountPercent,
            product.Unit,
            product.AllowsFractionalQuantity,
            product.RequiresPriceAtSale,
            product.CostPrice,
            product.Status);
    }
}

/// <summary>Hàng hoá vừa thêm: id để mở trang sửa, mã để báo người dùng.</summary>
public sealed record CreatedProduct(long Id, string Code);
