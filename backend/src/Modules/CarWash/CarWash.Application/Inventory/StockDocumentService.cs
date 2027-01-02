using System.Globalization;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using CarWash.Application.Abstractions;
using CarWash.Application.Cashbook;
using CarWash.Application.Catalog;
using CarWash.Application.Common;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;
using CarWash.Domain.Inventory;

namespace CarWash.Application.Inventory;

/// <summary>
/// Phiếu kho ở M24 (F45, F46; chỉ chủ tiệm, Api kiểm tra vai trò). Phiếu, biến động kho và phiếu chi đi kèm ghi trong một
/// transaction. Bấm hoặc gửi lại nhiều lần chỉ ghi một phiếu (NT19).
/// </summary>
public sealed class StockDocumentService(
    IUnitOfWork unitOfWork,
    IRowLocks rowLocks,
    ICarWashRowLocks carWashLocks,
    IProductRepository products,
    IStockDocumentRepository stockDocuments,
    IStockMovementRepository movements,
    IFundRepository funds,
    IFundEntryRepository fundEntries,
    ICodeGenerator codeGenerator,
    ICurrentUser currentUser,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    private const string IdempotencyScope = "car-wash.stock-document";
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public Task<StockDocumentResult> CreateAsync(StockDocumentInput input, CancellationToken cancellationToken)
    {
        IdempotencyCheck.EnsureValidKey(input.IdempotencyKey);
        var kind = StockDocumentKinds.ToDomain(input.Kind);

        return unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await rowLocks.LockIdempotencyKeyAsync(IdempotencyScope, input.IdempotencyKey, transactionToken);
                if (await stockDocuments.FindByIdempotencyKeyAsync(input.IdempotencyKey, transactionToken) is { } recorded)
                {
                    IdempotencyCheck.EnsureSameContent(SentContent.Of(input, kind), SentContent.Of(recorded), recorded.Id, recorded.Code);
                    return new StockDocumentResult(recorded.Id, recorded.Code);
                }

                // Bậc 6: khoá hàng hoá theo id rồi mới đọc tồn
                var productIds = input.Lines.Select(line => line.ProductId).Distinct().ToList();
                await carWashLocks.LockProductsAsync(productIds, transactionToken);
                var productsById = await LoadProductsAsync(productIds, transactionToken);
                if (productsById.Values.Any(product => product.TrashEntryId is not null))
                {
                    throw ProductErrors.NotFound();
                }

                var fund = input.FundId is { } fundId ? await FindFundAsync(fundId, transactionToken) : null;
                var lines = input.Lines
                    .Select(line => new StockLine(productsById[line.ProductId], line.Quantity, line.UnitPrice, line.BookQuantity))
                    .ToList();
                var alreadyOpened = kind == StockDocumentKind.Opening
                    ? await stockDocuments.ListProductIdsAlreadyOpenedAsync(productIds, transactionToken)
                    : new HashSet<long>();

                // Bậc 8: mọi mã cấp một lần. Chọn quỹ mà tổng 0đ thì không có phiếu chi (M24), mã PC đã cấp bị bỏ trống
                var prefixes = fund is null ? new[] { CodePrefix(kind) } : [CodePrefix(kind), FundEntry.PaymentVoucherCodePrefix];
                var codes = await codeGenerator.IssueAsync(prefixes, transactionToken);
                var now = timeProvider.GetUtcNow();
                var userId = CurrentUserId();
                var document = kind switch
                {
                    StockDocumentKind.Purchase => StockDocument.Purchase(codes[0], input.SupplierName, input.Note, fund?.Id, lines, input.IdempotencyKey, userId, now),
                    StockDocumentKind.Stocktake => StockDocument.Stocktake(codes[0], input.Note, lines, input.IdempotencyKey, userId, now),
                    _ => StockDocument.Opening(codes[0], input.Note, lines, alreadyOpened, input.IdempotencyKey, userId, now),
                };
                stockDocuments.Add(document);

                // Lưu để có id phiếu cho biến động kho và phiếu chi (9.3)
                await unitOfWork.SaveChangesAsync(transactionToken);
                foreach (var movement in document.ApplyToStock(productsById, now))
                {
                    movements.Add(movement);
                }

                if (fund is not null && document.TotalAmount > 0)
                {
                    fundEntries.Add(FundEntry.ForStockPurchase(codes[1], fund, document.Id, document.TotalAmount, document.Code, userId, now));
                }

                auditLogger.Log(
                    InventoryAudit.CreateStockDocumentAction,
                    InventoryAudit.StockDocumentsTable,
                    document.Id,
                    null,
                    new
                    {
                        document.Code,
                        input.Kind,
                        document.TotalAmount,
                        document.FundId,
                        Lines = document.Lines.Select(line => new { line.ProductId, line.Quantity, line.BookQuantity, line.UnitPrice }),
                    });
                return new StockDocumentResult(document.Id, document.Code);
            },
            cancellationToken);
    }

    /// <summary>6.6 quy tắc 7: huỷ phiếu nhập kèm lý do, giữ lại phiếu; phiếu chi đi kèm bị loại ở ngày của phiếu (quy tắc 18).</summary>
    public Task CancelAsync(long stockDocumentId, string reason, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Bậc 4: phiếu kho rồi phiếu chi đi kèm; bậc 6: hàng hoá. Khoá xong mới đọc trạng thái (N33)
                await carWashLocks.LockStockDocumentAsync(stockDocumentId, transactionToken);
                var document = await stockDocuments.FindForChangeAsync(stockDocumentId, transactionToken) ?? throw InventoryErrors.DocumentNotFound();
                var voucherId = await fundEntries.FindIdByStockDocumentAsync(document.Id, transactionToken);
                if (voucherId is { } id)
                {
                    await carWashLocks.LockFundEntriesAsync([id], transactionToken);
                }

                var productIds = document.Lines.Select(line => line.ProductId).Distinct().ToList();
                await carWashLocks.LockProductsAsync(productIds, transactionToken);
                var productsById = await LoadProductsAsync(productIds, transactionToken);

                var now = timeProvider.GetUtcNow();
                var userId = CurrentUserId();
                foreach (var movement in document.CancelPurchase(userId, reason, productsById, now))
                {
                    movements.Add(movement);
                }

                if (voucherId is { } entryId)
                {
                    (await fundEntries.ListForChangeAsync([entryId], transactionToken)).Single().CancelWithStockPurchase(userId, reason, now);
                }

                auditLogger.Log(
                    InventoryAudit.CancelStockDocumentAction,
                    InventoryAudit.StockDocumentsTable,
                    document.Id,
                    new { Status = DocumentStatuses.Active },
                    new { document.Code, Status = DocumentStatuses.Cancelled, document.CancelReason });
            },
            cancellationToken);

    private static string CodePrefix(StockDocumentKind kind) => kind switch
    {
        StockDocumentKind.Purchase => StockDocument.PurchaseCodePrefix,
        StockDocumentKind.Stocktake => StockDocument.StocktakeCodePrefix,
        _ => StockDocument.OpeningCodePrefix,
    };

    private async Task<Dictionary<long, Product>> LoadProductsAsync(List<long> productIds, CancellationToken transactionToken)
    {
        var loaded = await products.ListForChangeAsync(productIds, transactionToken);
        if (loaded.Count != productIds.Count)
        {
            throw ProductErrors.NotFound();
        }

        return loaded.ToDictionary(product => product.Id);
    }

    private async Task<Fund> FindFundAsync(long fundId, CancellationToken transactionToken) =>
        (await funds.ListForChangeAsync(CurrentBusinessLine, transactionToken)).SingleOrDefault(fund => fund.Id == fundId)
        ?? throw CashbookErrors.FundNotFound();

    private long CurrentUserId() =>
        currentUser.UserId ?? throw new InvalidOperationException("Phiếu kho chỉ làm từ app khi đã đăng nhập.");

    /// <summary>Phần người dùng gửi, để so khi gửi lại cùng mã. Tồn sổ là phần kiểm tra, không so.</summary>
    private sealed record SentContent(StockDocumentKind Kind, string? SupplierName, string? Note, long? FundId, string Lines)
    {
        public static SentContent Of(StockDocumentInput input, StockDocumentKind kind) => new(
            kind,
            NullIfBlank(input.SupplierName),
            NullIfBlank(input.Note),
            input.FundId,
            LinesText(input.Lines.Select(line => (line.ProductId, line.Quantity, line.UnitPrice))));

        public static SentContent Of(StockDocument document) => new(
            document.Kind,
            document.SupplierName,
            document.Note,
            document.FundId,
            LinesText(document.Lines.Select(line => (line.ProductId, line.Quantity, line.UnitPrice))));

        private static string? NullIfBlank(string? text) => string.IsNullOrWhiteSpace(text) ? null : NameRules.Normalize(text);

        // "0.###" để 5,5 app gửi bằng 5,500 cơ sở dữ liệu trả về
        private static string LinesText(IEnumerable<(long ProductId, decimal Quantity, long UnitPrice)> lines) =>
            string.Join(';', lines.Select(line => string.Create(CultureInfo.InvariantCulture, $"{line.ProductId}:{line.Quantity:0.###}:{line.UnitPrice}")));
    }
}
