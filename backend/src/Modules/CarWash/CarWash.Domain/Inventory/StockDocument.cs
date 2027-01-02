using AppManagers.Shared.Common;
using CarWash.Domain.Catalog;
using CarWash.Domain.Common;

namespace CarWash.Domain.Inventory;

/// <summary>Phiếu kho: nhập, kiểm kho, tồn ban đầu (mục 9.3, phieu_kho; M24). Dùng giờ máy chủ, không ghi lùi ngày (6.6 quy tắc 7).</summary>
public sealed class StockDocument
{
    public const string PurchaseCodePrefix = "NK";
    public const string StocktakeCodePrefix = "KK";
    public const string OpeningCodePrefix = "TD";
    public const int MaxSupplierNameLength = 100;
    public const int MaxNoteLength = 200;

    private readonly List<StockDocumentLine> _lines = [];

    private StockDocument()
    {
    }

    public long Id { get; private set; }

    public string Code { get; private set; } = null!;

    public StockDocumentKind Kind { get; private set; }

    public string? SupplierName { get; private set; }

    public string? Note { get; private set; }

    public long TotalAmount { get; private set; }

    public long? FundId { get; private set; }

    public DocumentStatus Status { get; private set; }

    public string? CancelReason { get; private set; }

    public long? CancelledById { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public long CreatedById { get; private set; }

    public string IdempotencyKey { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyList<StockDocumentLine> Lines => _lines;

    /// <summary>F45: nhập hàng; chọn quỹ thì use case tạo phiếu chi khi tổng lớn hơn 0 (M24). Một hàng có thể có nhiều dòng.</summary>
    public static StockDocument Purchase(
        string code,
        string? supplierName,
        string? note,
        long? fundId,
        IReadOnlyList<StockLine> lines,
        string idempotencyKey,
        long createdById,
        DateTimeOffset now)
    {
        RequireLines(lines);
        foreach (var line in lines)
        {
            RequireTracked(line.Product);
            QuantityRules.RequireValid(line.Quantity, line.Product.AllowsFractionalQuantity, line.Product.Name);
            RequireUnitPrice(line.UnitPrice);
        }

        var document = Create(code, StockDocumentKind.Purchase, note, idempotencyKey, createdById, now);
        document.SupplierName = NameRules.OptionalName(supplierName, MaxSupplierNameLength, "Nhà cung cấp");
        document.FundId = fundId;
        document.AddLines(lines.Select(line => StockDocumentLine.Create(line.Product.Id, line.Quantity, null, line.UnitPrice, now)));
        return document;
    }

    /// <summary>F46: số thực tế, cho phép 0; tồn sổ lưu lại để tra cứu (6.6 quy tắc 6).</summary>
    public static StockDocument Stocktake(string code, string? note, IReadOnlyList<StockLine> lines, string idempotencyKey, long createdById, DateTimeOffset now)
    {
        RequireCountLines(lines);
        var document = Create(code, StockDocumentKind.Stocktake, note, idempotencyKey, createdById, now);
        document.AddLines(lines.Select(line => StockDocumentLine.Create(line.Product.Id, line.Quantity, line.Product.StockQuantity, 0, now)));
        return document;
    }

    /// <summary>
    /// F46, 6.6 quy tắc 8 (N29): số đếm thực tế, kể cả khi đã lỡ bán. Mỗi lần bật theo dõi chỉ một lần, và chỉ khi chưa có phiếu
    /// nhập còn hiệu lực từ lúc bật.
    /// </summary>
    /// <param name="productIdsAlreadyOpened">Hàng đã có tồn ban đầu hoặc phiếu nhập còn hiệu lực từ lúc bật theo dõi.</param>
    public static StockDocument Opening(
        string code,
        string? note,
        IReadOnlyList<StockLine> lines,
        IReadOnlySet<long> productIdsAlreadyOpened,
        string idempotencyKey,
        long createdById,
        DateTimeOffset now)
    {
        RequireCountLines(lines);
        foreach (var line in lines)
        {
            RequireUnitPrice(line.UnitPrice);
            if (productIdsAlreadyOpened.Contains(line.Product.Id))
            {
                throw InventoryErrors.OpeningNotAllowed(line.Product);
            }
        }

        var document = Create(code, StockDocumentKind.Opening, note, idempotencyKey, createdById, now);
        document.AddLines(lines.Select(line => StockDocumentLine.Create(line.Product.Id, line.Quantity, line.Product.StockQuantity, line.UnitPrice, now)));
        return document;
    }

    /// <summary>Ghi các dòng vào kho theo thứ tự dòng. Gọi sau khi đã lưu phiếu để có id.</summary>
    public IReadOnlyList<StockMovement> ApplyToStock(IReadOnlyDictionary<long, Product> products, DateTimeOffset now) =>
    [
        .. _lines.Select(line => Kind switch
        {
            StockDocumentKind.Purchase => StockLedger.Purchase(products[line.ProductId], line.Quantity, line.UnitPrice, Id, now),
            StockDocumentKind.Stocktake => StockLedger.Stocktake(products[line.ProductId], line.Quantity, Id, now),
            StockDocumentKind.Opening => StockLedger.Open(products[line.ProductId], line.Quantity, line.UnitPrice, Id, now),
            _ => throw new InvalidOperationException($"Chưa ghi kho được loại phiếu {Kind}."),
        }),
    ];

    /// <summary>
    /// 6.6 quy tắc 7: chỉ huỷ phiếu nhập; trừ số đã nhập, bỏ khỏi giá vốn bình quân. Hàng đã tắt theo dõi, hoặc phiếu của lần theo dõi trước, thì không đổi kho,
    /// như huỷ hoá đơn (quy tắc 4). Phiếu chi đi kèm do use case huỷ.
    /// </summary>
    public IReadOnlyList<StockMovement> CancelPurchase(long cancelledById, string reason, IReadOnlyDictionary<long, Product> products, DateTimeOffset now)
    {
        if (Kind != StockDocumentKind.Purchase)
        {
            throw InventoryErrors.DocumentNotPurchase();
        }

        if (Status == DocumentStatus.Cancelled)
        {
            throw InventoryErrors.DocumentAlreadyCancelled();
        }

        CancelReason = CancelReasons.RequireForDocument(reason);
        Status = DocumentStatus.Cancelled;
        CancelledById = cancelledById;
        CancelledAt = now;
        UpdatedAt = now;
        return
        [
            .. _lines
                .Where(line => products[line.ProductId].TracksStockSince(CreatedAt))
                .Select(line => StockLedger.CancelPurchase(products[line.ProductId], line.Quantity, line.UnitPrice, Id, now)),
        ];
    }

    /// <summary>
    /// Phiếu vào Thùng rác (F54): tồn như chưa có phiếu. Hàng đã tắt theo dõi, hoặc phiếu của lần theo dõi trước, thì không đổi kho (6.6 quy tắc 7).
    /// </summary>
    /// <param name="recorded">Mọi biến động đã ghi của phiếu.</param>
    public IReadOnlyList<StockMovement> Reverse(IReadOnlyDictionary<long, Product> products, IReadOnlyList<StockMovement> recorded, DateTimeOffset now) =>
        Kind == StockDocumentKind.Purchase
            ? [.. TrackedLines(products).Select(line => StockLedger.CancelPurchase(products[line.ProductId], line.Quantity, line.UnitPrice, Id, now))]
            : [.. FirstChanges(products, recorded).Select(change => StockLedger.Correct(products[change.ProductId], change.Kind, -change.Quantity, Id, now))];

    /// <summary>Khôi phục phiếu: ghi lại đúng phần <see cref="Reverse"/> đã bỏ.</summary>
    public IReadOnlyList<StockMovement> ApplyAgain(IReadOnlyDictionary<long, Product> products, IReadOnlyList<StockMovement> recorded, DateTimeOffset now) =>
        Kind == StockDocumentKind.Purchase
            ? [.. TrackedLines(products).Select(line => StockLedger.Purchase(products[line.ProductId], line.Quantity, line.UnitPrice, Id, now))]
            : [.. FirstChanges(products, recorded).Select(change => StockLedger.Correct(products[change.ProductId], change.Kind, change.Quantity, Id, now))];

    private IEnumerable<StockDocumentLine> TrackedLines(IReadOnlyDictionary<long, Product> products) =>
        _lines.Where(line => products[line.ProductId].TracksStockSince(CreatedAt));

    // Kiểm kho, tồn ban đầu ghi chênh lệch lúc lưu phiếu; các biến động sau đó của phiếu là lần xoá, khôi phục trước
    private IEnumerable<StockMovement> FirstChanges(IReadOnlyDictionary<long, Product> products, IReadOnlyList<StockMovement> recorded) =>
        recorded.GroupBy(movement => movement.ProductId).Select(group => group.First()).Where(change => products[change.ProductId].TracksStockSince(CreatedAt));

    private static StockDocument Create(string code, StockDocumentKind kind, string? note, string idempotencyKey, long createdById, DateTimeOffset now) => new()
    {
        Code = code,
        Kind = kind,
        Note = NameRules.OptionalName(note, MaxNoteLength, "Ghi chú"),
        Status = DocumentStatus.Active,
        CreatedById = createdById,
        IdempotencyKey = idempotencyKey,
        CreatedAt = now,
        UpdatedAt = now,
    };

    private void AddLines(IEnumerable<StockDocumentLine> lines)
    {
        _lines.AddRange(lines);
        TotalAmount = _lines.Sum(line => line.LineAmount);
    }

    private static void RequireLines(IReadOnlyList<StockLine> lines)
    {
        if (lines.Count == 0)
        {
            throw InventoryErrors.EmptyDocument();
        }
    }

    // Kiểm kho, tồn ban đầu: mỗi hàng một số đếm; tồn sổ phải đúng số app đang thấy (M24: tồn đổi trong lúc kiểm)
    private static void RequireCountLines(IReadOnlyList<StockLine> lines)
    {
        RequireLines(lines);
        if (lines.GroupBy(line => line.Product.Id).FirstOrDefault(group => group.Count() > 1) is { } duplicate)
        {
            throw InventoryErrors.DuplicateLine(duplicate.First().Product);
        }

        foreach (var line in lines)
        {
            RequireTracked(line.Product);
            QuantityRules.RequireValidCount(line.Quantity, line.Product.AllowsFractionalQuantity, line.Product.Name);
            if (line.SeenBookQuantity != line.Product.StockQuantity)
            {
                throw InventoryErrors.StockChanged(line.Product);
            }
        }
    }

    private static void RequireTracked(Product product)
    {
        if (!product.IsStockTracked)
        {
            throw InventoryErrors.NotTracked(product);
        }
    }

    private static void RequireUnitPrice(long unitPrice)
    {
        if (unitPrice < 0 || unitPrice > ProductPricing.MaxSalePrice)
        {
            throw InventoryErrors.InvalidUnitPrice();
        }
    }
}
