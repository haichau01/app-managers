using AppManagers.Shared.Common;
using CarWash.Domain.Common;

namespace CarWash.Domain.Cashbook;

/// <summary>Giao dịch quỹ: phiếu thu, phiếu chi, chuyển quỹ (mục 9.3, giao_dich_quy). Tạo qua factory theo loại.</summary>
public sealed class FundEntry
{
    private FundEntry()
    {
    }

    public const string ReceiptCodePrefix = "PT";

    /// <summary>
    /// Phiếu thu tự tạo cho một khoản thanh toán của hoá đơn (F26). Mã PT đã cấp sẵn trong cùng lần cấp với mã HD.
    /// Giờ thu là giờ hoàn tất.
    /// </summary>
    public static FundEntry ForSale(
        string code,
        long fundId,
        long orderId,
        long paymentId,
        long amount,
        string invoiceCode,
        long createdById,
        DateTimeOffset occurredAt) => new()
    {
        Code = code,
        FundId = fundId,
        Direction = FundDirection.In,
        Kind = FundEntryKind.Sale,
        Amount = amount,
        OccurredAt = occurredAt,
        Description = $"Thu bán hàng {invoiceCode}",
        OrderId = orderId,
        PaymentId = paymentId,
        Status = DocumentStatus.Active,
        CreatedById = createdById,
        CreatedAt = occurredAt,
        UpdatedAt = occurredAt,
    };

    /// <summary>
    /// Phần thu dư của đơn vướng khi ghi thành hoá đơn (mục 4.10, quy tắc 8): thu khác vào quỹ đã nhận, trỏ tới hoá đơn. Huỷ
    /// hoá đơn không hoàn phần này.
    /// </summary>
    public static FundEntry ForOfflineExcess(
        string code,
        long fundId,
        long orderId,
        long amount,
        string invoiceCode,
        long createdById,
        DateTimeOffset occurredAt) => new()
    {
        Code = code,
        FundId = fundId,
        Direction = FundDirection.In,
        Kind = FundEntryKind.OtherIn,
        Amount = amount,
        OccurredAt = occurredAt,
        Description = $"Thu dư của hoá đơn {invoiceCode}",
        OrderId = orderId,
        Status = DocumentStatus.Active,
        CreatedById = createdById,
        CreatedAt = occurredAt,
        UpdatedAt = occurredAt,
    };

    /// <summary>Phiếu thu tự tạo cho một phiếu thu nợ (F42): đúng quỹ, đúng số thực giữ, giờ của phiếu thu nợ.</summary>
    public static FundEntry ForDebtCollection(
        string code,
        long fundId,
        long debtReceiptId,
        long amount,
        string debtReceiptCode,
        long createdById,
        DateTimeOffset occurredAt) => new()
    {
        Code = code,
        FundId = fundId,
        Direction = FundDirection.In,
        Kind = FundEntryKind.DebtCollection,
        Amount = amount,
        OccurredAt = occurredAt,
        Description = $"Thu nợ {debtReceiptCode}",
        DebtReceiptId = debtReceiptId,
        Status = DocumentStatus.Active,
        CreatedById = createdById,
        CreatedAt = occurredAt,
        UpdatedAt = occurredAt,
    };

    public const string PaymentVoucherCodePrefix = "PC";

    /// <summary>
    /// F45: phiếu chi tiền hàng khi phiếu nhập chọn "Trả tiền từ quỹ" và tổng lớn hơn 0 (M24). Quỹ phải còn dùng, như phiếu tay (T43).
    /// </summary>
    public static FundEntry ForStockPurchase(string code, Fund fund, long stockDocumentId, long amount, string stockDocumentCode, long createdById, DateTimeOffset occurredAt)
    {
        if (!fund.IsActive)
        {
            throw CashbookErrors.FundInactive();
        }

        return new FundEntry
        {
            Code = code,
            FundId = fund.Id,
            Direction = FundDirection.Out,
            Kind = FundEntryKind.StockPurchase,
            Amount = amount,
            OccurredAt = occurredAt,
            Description = $"Nhập hàng {stockDocumentCode}",
            StockDocumentId = stockDocumentId,
            Status = DocumentStatus.Active,
            CreatedById = createdById,
            CreatedAt = occurredAt,
            UpdatedAt = occurredAt,
        };
    }

    /// <summary>
    /// Phiếu chi hoàn tiền khi huỷ hoá đơn (6.1 quy tắc 12): ngày huỷ, đúng quỹ đã nhận, một phiếu cho mỗi khoản thanh toán.
    /// Phiếu thu cũ giữ nguyên.
    /// </summary>
    public static FundEntry ForRefund(
        string code,
        long fundId,
        long orderId,
        long paymentId,
        long amount,
        string invoiceCode,
        long createdById,
        DateTimeOffset occurredAt) => new()
    {
        Code = code,
        FundId = fundId,
        Direction = FundDirection.Out,
        Kind = FundEntryKind.Refund,
        Amount = amount,
        OccurredAt = occurredAt,
        Description = $"Hoàn tiền huỷ {invoiceCode}",
        OrderId = orderId,
        PaymentId = paymentId,
        Status = DocumentStatus.Active,
        CreatedById = createdById,
        CreatedAt = occurredAt,
        UpdatedAt = occurredAt,
    };

    public const string TransferCodePrefix = "CQ";
    public const int MaxDescriptionLength = 200;
    // T42: cùng giới hạn với số dư ban đầu
    public const long MaxManualAmount = Fund.MaxOpeningBalanceMagnitude;

    /// <summary>Phiếu thu tay ở M14 (F27), loại thu khác, không gắn đơn. Mã PT và mã chống trùng do use case cấp.</summary>
    public static FundEntry ManualReceipt(
        string code,
        Fund fund,
        long amount,
        string description,
        string idempotencyKey,
        long createdById,
        DateTimeOffset occurredAt,
        DateTimeOffset now) =>
        Manual(code, fund, FundDirection.In, FundEntryKind.OtherIn, amount, RequireDescription(description), idempotencyKey, createdById, occurredAt, now);

    /// <summary>Phiếu chi tay ở M14 (F27, F52).</summary>
    /// <param name="expenseType">Trống khi bản app cũ gửi: báo cáo ghi "Chưa phân loại".</param>
    public static FundEntry ManualPayment(
        string code,
        Fund fund,
        long amount,
        ExpenseType? expenseType,
        string? description,
        string idempotencyKey,
        long createdById,
        DateTimeOffset occurredAt,
        DateTimeOffset now)
    {
        if (expenseType is { IsActive: false })
        {
            throw CashbookErrors.ExpenseTypeInactive();
        }

        var text = PaymentDescription(expenseType, description);
        var entry = Manual(code, fund, FundDirection.Out, FundEntryKind.OtherOut, amount, text, idempotencyKey, createdById, occurredAt, now);
        entry.ExpenseTypeId = expenseType?.Id;
        return entry;
    }

    /// <summary>Nội dung sẽ ghi cho phiếu chi tay: đã chọn loại chi thì ghi chú để trống được, khi đó lấy tên loại chi (M14).</summary>
    public static string PaymentDescription(ExpenseType? expenseType, string? description) =>
        expenseType is null
            ? RequireDescription(description ?? "")
            : NameRules.OptionalName(description, MaxDescriptionLength, "Ghi chú") ?? expenseType.Name;

    /// <summary>
    /// Chuyển quỹ ở M14 (F28): hai dòng cùng mã CQ và mã chống trùng, chi ở quỹ đi, thu ở quỹ đến (mục 9.3). Lý do không bắt
    /// buộc; để trống thì ghi tên hai quỹ, vì cột nội dung bắt buộc.
    /// </summary>
    public static IReadOnlyList<FundEntry> ManualTransfer(
        string code,
        Fund fromFund,
        Fund toFund,
        long amount,
        string? description,
        string idempotencyKey,
        long createdById,
        DateTimeOffset occurredAt,
        DateTimeOffset now)
    {
        if (fromFund.Id == toFund.Id)
        {
            throw CashbookErrors.SameFundTransfer();
        }

        var text = TransferDescription(fromFund, toFund, description);
        return
        [
            Manual(code, fromFund, FundDirection.Out, FundEntryKind.FundTransfer, amount, text, idempotencyKey, createdById, occurredAt, now),
            Manual(code, toFund, FundDirection.In, FundEntryKind.FundTransfer, amount, text, idempotencyKey, createdById, occurredAt, now),
        ];
    }

    /// <summary>Nội dung sẽ ghi cho một lần chuyển quỹ; dùng cả khi so lần gửi lại với phiếu đã ghi.</summary>
    public static string TransferDescription(Fund fromFund, Fund toFund, string? description) =>
        NameRules.OptionalName(description, MaxDescriptionLength, "Lý do") is { } text ? text : $"Chuyển từ {fromFund.Name} sang {toFund.Name}";

    /// <summary>Nội dung sẽ ghi cho phiếu thu tay, hay phiếu chi chưa có loại chi: lý do 1–200 ký tự (M14).</summary>
    public static string RequireDescription(string description) => NameRules.RequireName(description, MaxDescriptionLength, "Lý do");

    /// <summary>Phiếu tạo tay ở M14. Phiếu tự tạo từ hoá đơn, thu nợ, phiếu nhập chỉ huỷ theo chứng từ gốc.</summary>
    public bool IsManual => Kind is FundEntryKind.OtherOut or FundEntryKind.FundTransfer || (Kind == FundEntryKind.OtherIn && OrderId is null);

    /// <summary>
    /// Huỷ phiếu tay kèm lý do (F27). Phiếu giữ lại, bị loại khỏi quỹ ở ngày của phiếu (6.1 quy tắc 18). Use case khoá phiếu
    /// rồi mới gọi; chuyển quỹ thì gọi cho cả hai đầu.
    /// </summary>
    public void Cancel(long cancelledById, string reason, DateTimeOffset now)
    {
        if (!IsManual)
        {
            throw CashbookErrors.FundEntryNotManual();
        }

        MarkCancelled(cancelledById, reason, now);
    }

    /// <summary>
    /// Huỷ phiếu thu quỹ cùng phiếu thu nợ (6.5 quy tắc 4): loại khỏi quỹ ở ngày của phiếu, như quy tắc 18. Use case huỷ phiếu
    /// thu nợ khoá phiếu này rồi mới gọi.
    /// </summary>
    public void CancelWithDebtReceipt(long cancelledById, string reason, DateTimeOffset now)
    {
        if (Kind != FundEntryKind.DebtCollection)
        {
            throw new InvalidOperationException("Chỉ phiếu thu nợ mới huỷ theo phiếu thu nợ.");
        }

        MarkCancelled(cancelledById, reason, now);
    }

    /// <summary>Huỷ phiếu chi cùng phiếu nhập (6.6 quy tắc 7): loại khỏi quỹ ở ngày của phiếu, như quy tắc 18.</summary>
    public void CancelWithStockPurchase(long cancelledById, string reason, DateTimeOffset now)
    {
        if (Kind != FundEntryKind.StockPurchase)
        {
            throw new InvalidOperationException("Chỉ phiếu chi nhập hàng mới huỷ theo phiếu nhập.");
        }

        MarkCancelled(cancelledById, reason, now);
    }

    private void MarkCancelled(long cancelledById, string reason, DateTimeOffset now)
    {
        if (Status == DocumentStatus.Cancelled)
        {
            throw CashbookErrors.FundEntryAlreadyCancelled();
        }

        CancelReason = CancelReasons.RequireForDocument(reason);
        Status = DocumentStatus.Cancelled;
        CancelledById = cancelledById;
        CancelledAt = now;
        UpdatedAt = now;
    }

    // M14: số tiền nguyên lớn hơn 0; thời gian không ở tương lai, không trước ngày bắt đầu của quỹ (6.1 quy tắc 16)
    private static FundEntry Manual(
        string code,
        Fund fund,
        FundDirection direction,
        FundEntryKind kind,
        long amount,
        string description,
        string idempotencyKey,
        long createdById,
        DateTimeOffset occurredAt,
        DateTimeOffset now)
    {
        // T43: quỹ ngừng dùng không nhận hay trả tiền nữa; phiếu đã ghi vẫn huỷ được
        if (!fund.IsActive)
        {
            throw CashbookErrors.FundInactive();
        }

        if (amount is <= 0 or > MaxManualAmount)
        {
            throw CashbookErrors.InvalidFundEntryAmount();
        }

        if (occurredAt > now || VietnamClock.DateOf(occurredAt) < fund.StartDate)
        {
            throw CashbookErrors.InvalidFundEntryTime(fund.StartDate);
        }

        return new FundEntry
        {
            Code = code,
            FundId = fund.Id,
            Direction = direction,
            Kind = kind,
            Amount = amount,
            OccurredAt = occurredAt,
            Description = description,
            IdempotencyKey = idempotencyKey,
            Status = DocumentStatus.Active,
            CreatedById = createdById,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    /// <summary>
    /// Phiếu chi hoàn phần tiền thu nợ đã trừ vào hoá đơn bị huỷ (6.5 quy tắc 5): ngày huỷ, đúng quỹ của phiếu thu nợ, một
    /// phiếu cho mỗi phân bổ. Phiếu thu nợ giữ nguyên.
    /// </summary>
    public static FundEntry ForDebtRefund(
        string code,
        long fundId,
        long orderId,
        long debtAllocationId,
        long amount,
        string invoiceCode,
        long createdById,
        DateTimeOffset occurredAt) => new()
    {
        Code = code,
        FundId = fundId,
        Direction = FundDirection.Out,
        Kind = FundEntryKind.Refund,
        Amount = amount,
        OccurredAt = occurredAt,
        Description = $"Hoàn tiền thu nợ huỷ {invoiceCode}",
        OrderId = orderId,
        DebtAllocationId = debtAllocationId,
        Status = DocumentStatus.Active,
        CreatedById = createdById,
        CreatedAt = occurredAt,
        UpdatedAt = occurredAt,
    };

    /// <summary>Theo hoá đơn vào Thùng rác (F54): như chưa từng có phiếu, khác với huỷ.</summary>
    public void MoveToTrash(DateTimeOffset now)
    {
        DeletedAt = now;
        UpdatedAt = now;
    }

    public void RestoreFromTrash(DateTimeOffset now)
    {
        DeletedAt = null;
        UpdatedAt = now;
    }

    public long Id { get; private set; }

    public string Code { get; private set; } = null!;

    public long FundId { get; private set; }

    public FundDirection Direction { get; private set; }

    public FundEntryKind Kind { get; private set; }

    public long Amount { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public string Description { get; private set; } = null!;

    public long? OrderId { get; private set; }

    public long? PaymentId { get; private set; }

    public long? DebtReceiptId { get; private set; }

    public long? DebtAllocationId { get; private set; }

    public long? StockDocumentId { get; private set; }

    /// <summary>Chỉ có ở phiếu chi tay (F52); trống là chưa phân loại.</summary>
    public long? ExpenseTypeId { get; private set; }

    public string? IdempotencyKey { get; private set; }

    public DocumentStatus Status { get; private set; }

    public string? CancelReason { get; private set; }

    public long? CancelledById { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    /// <summary>Lúc vào Thùng rác cùng hoá đơn (F54); trống là chưa xoá.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    public long CreatedById { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
