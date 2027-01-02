using AppManagers.Shared.Settings.Application;
using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Abstractions;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Catalog;
using CarWash.Domain.Inventory;
using CarWash.Domain.Receivables;
using CarWash.Domain.Sales;
using CarWash.Domain.Trash;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure;

/// <summary>
/// Dữ liệu thử của rửa xe (mục 4.7 bước 5): đơn, khoản thanh toán, giao dịch quỹ, phiếu thu nợ, phiếu và biến động kho, đơn chờ xử lý.
/// Cần tài khoản chủ cơ sở dữ liệu: app không có quyền TRUNCATE, cũng không xoá được biến động kho (bảng chỉ thêm).
/// </summary>
internal sealed class CarWashTestDataEraser(AppDbContext dbContext, TimeProvider timeProvider) : ITestDataEraser
{
    public string ModuleName => "car-wash";

    public string ResetAction => TestDataReset.ResetTestDataAction;

    private static readonly Type[] ErasedEntities =
    [
        typeof(Order), typeof(OrderLine), typeof(Payment), typeof(PendingOrder),
        typeof(FundEntry),
        typeof(DebtReceipt), typeof(DebtAllocation),
        typeof(StockDocument), typeof(StockDocumentLine), typeof(StockMovement),
        typeof(CarWashPurgedRow),
    ];

    // Mã hàng hoá (SP) giữ nguyên vì hàng hoá được giữ
    private static readonly IReadOnlyList<string> CodePrefixes =
    [
        Order.OrderCodePrefix, Order.InvoiceCodePrefix,
        FundEntry.ReceiptCodePrefix, FundEntry.PaymentVoucherCodePrefix, FundEntry.TransferCodePrefix,
        DebtReceipt.CodePrefix,
        StockDocument.PurchaseCodePrefix, StockDocument.StocktakeCodePrefix, StockDocument.OpeningCodePrefix,
    ];

    public Task<IReadOnlyList<string>> ListCodePrefixesAsync(CancellationToken cancellationToken) => Task.FromResult(CodePrefixes);

    public async Task<IReadOnlyDictionary<string, long>> CountAsync(CancellationToken cancellationToken)
    {
        var rows = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var table in Tables())
        {
            rows[table] = await CountRowsAsync(table, cancellationToken);
        }

        return rows;
    }

    public async Task<IReadOnlyDictionary<string, long>> EraseAsync(DateOnly today, CancellationToken cancellationToken)
    {
        // Tên bảng lấy từ model EF, không từ người nhập, nên ghép thẳng vào câu SQL được
        var tables = string.Join(", ", Tables());

        // Khoá trước khi đếm để số dòng ghi nhật ký đúng bằng số dòng bị xoá
        var lockTables = "LOCK TABLE " + tables + " IN ACCESS EXCLUSIVE MODE";
        await dbContext.Database.ExecuteSqlRawAsync(lockTables, cancellationToken);
        var erasedRows = await CountAsync(cancellationToken);

        // Một câu cho mọi bảng: khoá ngoại giữa các bảng này không cản. Không CASCADE: bảng giữ lại
        // (hàng hoá, khách...) mà trỏ tới bảng bị xoá thì PostgreSQL báo lỗi, không xoá lan sang.
        // Không RESTART IDENTITY: id cũ còn trong nhật ký, dùng lại sẽ trỏ nhầm sang bản ghi mới
        var truncate = "TRUNCATE TABLE " + tables;
        await dbContext.Database.ExecuteSqlRawAsync(truncate, cancellationToken);

        // Hoá đơn, phiếu vừa xoá thì lần xoá của chúng trong Thùng rác không còn gì; lần xoá hàng hoá, khách thì giữ
        TrashKind[] documentKinds = [TrashKind.Invoice, TrashKind.DraftOrder, TrashKind.DebtReceipt, TrashKind.FundEntry, TrashKind.StockDocument];
        await dbContext.Set<CarWashTrashEntry>().Where(entry => documentKinds.Contains(entry.Kind)).ExecuteDeleteAsync(cancellationToken);

        var now = timeProvider.GetUtcNow();
        await dbContext.Set<Fund>().ExecuteUpdateAsync(
            setters => setters
                .SetProperty(fund => fund.OpeningBalance, 0L)
                .SetProperty(fund => fund.StartDate, today)
                .SetProperty(fund => fund.UpdatedAt, now),
            cancellationToken);

        // Hàng không theo dõi kho giữ giá vốn nhập tay (người dùng chọn 07/12/2026)
        await dbContext.Set<Product>()
            .Where(product => product.IsStockTracked)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(product => product.StockQuantity, 0m)
                    .SetProperty(product => product.CostPrice, 0m)
                    .SetProperty(product => product.UpdatedAt, now),
                cancellationToken);

        return erasedRows;
    }

    private IEnumerable<string> Tables() => ErasedEntities.Select(TableOf);

    // Tên có schema: bảng phòng trọ trùng tên (rental.funds) không bị xoá nhầm
    private string TableOf(Type entity)
    {
        var entityType = dbContext.Model.FindEntityType(entity)
            ?? throw new InvalidOperationException($"{entity.Name} chưa có trong AppDbContext.");
        return DatabaseTables.QualifiedName(entityType);
    }

    // Tên bảng lấy từ model EF, không từ người nhập, nên ghép thẳng vào câu SQL được
    private async Task<long> CountRowsAsync(string table, CancellationToken cancellationToken)
    {
        var countRows = "SELECT count(*) AS \"Value\" FROM " + table;
        return (await dbContext.Database.SqlQueryRaw<long>(countRows).ToListAsync(cancellationToken))[0];
    }
}
