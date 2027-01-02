using AppManagers.Shared.Common;
using Rental.Domain.Billing;
using Rental.Domain.Properties;

namespace Rental.Domain.Cashbook;

/// <summary>Giao dịch quỹ của khu: phiếu thu, phiếu chi, một đầu của lần chuyển quỹ (mục 17.9, giao_dich_quy_khu).</summary>
public sealed class FundEntry
{
    public const string ReceiptCodeSuffix = "PT";
    public const string PaymentCodeSuffix = "PC";
    public const string TransferCodeSuffix = "CQ";
    public const int MaxDescriptionLength = 200;
    public const int MaxCancelReasonLength = 200;

    private readonly List<BillAllocation> _billAllocations = [];

    private FundEntry()
    {
    }

    /// <summary>Phiếu thu khác, ghi tay.</summary>
    public static FundEntry CreateReceipt(
        string code, Fund fund, long amount, string description, FundEntryOrigin origin) =>
        Create(code, fund, FundDirection.In, FundEntryKind.OtherIn, amount, description, origin);

    /// <summary>Phiếu chi ghi tay là chi phí của khu (PF17).</summary>
    public static FundEntry CreateExpense(
        string code, Fund fund, long amount, string description, FundEntryOrigin origin) =>
        Create(code, fund, FundDirection.Out, FundEntryKind.Expense, amount, description, origin);

    /// <summary>Phiếu thu Nhận cọc của một hợp đồng (PF10).</summary>
    public static FundEntry CreateDeposit(string code, Fund fund, long amount, long leaseId, string roomCode, FundEntryOrigin origin)
    {
        var entry = Create(code, fund, FundDirection.In, FundEntryKind.DepositIn, amount, $"Nhận cọc phòng {roomCode}", origin);
        entry.LeaseId = leaseId;
        return entry;
    }

    /// <summary>Phiếu chi Trả cọc khi trả phòng (PF10, 17.5 quy tắc 18).</summary>
    public static FundEntry CreateDepositRefund(string code, Fund fund, long amount, long leaseId, string roomCode, FundEntryOrigin origin)
    {
        var entry = Create(code, fund, FundDirection.Out, FundEntryKind.DepositOut, amount, $"Trả cọc phòng {roomCode}", origin);
        entry.LeaseId = leaseId;
        return entry;
    }

    /// <summary>
    /// Phiếu chi Trả lại tiền phòng khi trả phòng: đã thu nhiều hơn hoá đơn cuối (17.5 quy tắc 17a). Giảm phần đã thu của hoá đơn đó.
    /// </summary>
    public static FundEntry CreateRentRefund(string code, Fund fund, long amount, Bill finalBill, string roomCode, FundEntryOrigin origin)
    {
        var entry = Create(code, fund, FundDirection.Out, FundEntryKind.RentOut, amount, $"Trả lại tiền phòng {roomCode}", origin);
        entry.LeaseId = finalBill.LeaseId;
        entry._billAllocations.AddRange(BillAllocation.SplitOldestFirst(amount, [new BillDebt(finalBill.Id, finalBill.Period, amount)], origin.Now));
        return entry;
    }

    /// <summary>Phiếu thu tiền phòng, kèm phần trả vào từng hoá đơn (PF05, 17.5 quy tắc 14).</summary>
    /// <param name="debts">Các hoá đơn còn nợ của hợp đồng.</param>
    public static FundEntry CreateRentReceipt(
        string code, Fund fund, long amount, long leaseId, string roomCode, IReadOnlyList<BillDebt> debts, FundEntryOrigin origin)
    {
        var debtsOldestFirst = debts.OrderBy(debt => debt.Period).ToList();
        var allocations = BillAllocation.SplitOldestFirst(amount, debtsOldestFirst, origin.Now);
        var firstMonth = $"T{debtsOldestFirst[0].Period:MM}";
        var lastMonth = $"T{debtsOldestFirst[allocations.Count - 1].Period:MM}";
        var months = allocations.Count == 1 ? firstMonth : $"{firstMonth}–{lastMonth}";

        var entry = Create(code, fund, FundDirection.In, FundEntryKind.RentIn, amount, $"Thu hoá đơn {months} phòng {roomCode}", origin);
        entry.LeaseId = leaseId;
        entry._billAllocations.AddRange(allocations);
        return entry;
    }

    /// <summary>
    /// Chuyển quỹ: dòng chi ở quỹ đi, dòng thu ở quỹ đến. Cùng khu thì hai dòng chung một mã; khác khu thì mỗi dòng mang mã của
    /// khu mình (mục 17.9). Lưu xong mới gọi <see cref="LinkTransfer"/>, vì hai dòng trỏ tới id của nhau.
    /// </summary>
    public static (FundEntry Outgoing, FundEntry Incoming) CreateTransfer(
        string outgoingCode, Fund fromFund, string incomingCode, Fund toFund, long amount, string? description, FundEntryOrigin origin)
    {
        if (fromFund.Id == toFund.Id)
        {
            throw CashbookErrors.SameFundTransfer();
        }

        // Mã chống trùng chỉ ở dòng chi: một lần gửi là một lần chuyển, dòng thu tìm qua dòng chi
        var incomingOrigin = origin with { IdempotencyKey = null };
        return (
            Create(
                outgoingCode, fromFund, FundDirection.Out, FundEntryKind.FundTransfer, amount,
                OutgoingDescription(fromFund, toFund, description), origin),
            Create(
                incomingCode, toFund, FundDirection.In, FundEntryKind.FundTransfer, amount,
                IncomingDescription(fromFund, toFund, description), incomingOrigin));
    }

    public static void LinkTransfer(FundEntry outgoing, FundEntry incoming)
    {
        outgoing.CounterpartEntryId = incoming.Id;
        incoming.CounterpartEntryId = outgoing.Id;
    }

    /// <summary>Nội dung của dòng chi; dùng cả khi so lần gửi lại với phiếu đã ghi.</summary>
    public static string OutgoingDescription(Fund fromFund, Fund toFund, string? description) =>
        OptionalDescription(description) ?? (IsWithinOneProperty(fromFund, toFund) ? NameBothFunds(fromFund, toFund) : "Chuyển sang nhà trọ khác");

    public static string RequireDescription(string? description) =>
        NameRules.RequireName(description ?? "", MaxDescriptionLength, "Lý do");

    /// <summary>Tiền tố mã phiếu của một khu: KA-PT (mục 17.9).</summary>
    public static string CodePrefixOf(string propertyCode, string suffix) => propertyCode + PropertyCode.Separator + suffix;

    public long Id { get; private set; }

    public string Code { get; private set; } = null!;

    public long FundId { get; private set; }

    public FundDirection Direction { get; private set; }

    public FundEntryKind Kind { get; private set; }

    public long Amount { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public string Description { get; private set; } = null!;

    public string? IdempotencyKey { get; private set; }

    /// <summary>Đầu kia của lần chuyển quỹ; null với phiếu khác.</summary>
    public long? CounterpartEntryId { get; private set; }

    /// <summary>Hợp đồng của phiếu Nhận cọc, Trả cọc, Thu tiền phòng, Trả lại tiền phòng; null với phiếu khác.</summary>
    public long? LeaseId { get; private set; }

    public FundEntryStatus Status { get; private set; }

    public string? CancelReason { get; private set; }

    public long? CancelledById { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    /// <summary>Lúc vào Thùng rác cùng hoá đơn (PF26); trống là chưa xoá.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    public long CreatedById { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Phần trả vào, hoặc lấy ra khỏi, từng hoá đơn; trống với phiếu không phải Thu hay Trả lại tiền phòng.</summary>
    public IReadOnlyList<BillAllocation> BillAllocations => _billAllocations;

    /// <summary>Phiếu giữ lại, bị loại khỏi quỹ ở ngày của phiếu (như 6.1 quy tắc 18). Chuyển quỹ thì gọi cho cả hai đầu.</summary>
    public void Cancel(long cancelledById, string? reason, DateTimeOffset now)
    {
        if (Status == FundEntryStatus.Cancelled)
        {
            throw CashbookErrors.AlreadyCancelled();
        }

        CancelReason = NameRules.RequireName(reason ?? "", MaxCancelReasonLength, "Lý do huỷ");
        Status = FundEntryStatus.Cancelled;
        CancelledById = cancelledById;
        CancelledAt = now;
        UpdatedAt = now;
    }

    /// <summary>Theo hoá đơn vào Thùng rác (PF26): như chưa từng có phiếu, khác với huỷ.</summary>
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

    private static FundEntry Create(
        string code, Fund fund, FundDirection direction, FundEntryKind kind, long amount, string description, FundEntryOrigin origin)
    {
        if (!fund.IsActive)
        {
            throw CashbookErrors.FundInactive();
        }

        if (amount is <= 0 or > Fund.MaxAmount)
        {
            throw CashbookErrors.InvalidAmount();
        }

        if (origin.OccurredAt > origin.Now || VietnamClock.DateOf(origin.OccurredAt) < fund.StartDate)
        {
            throw CashbookErrors.InvalidTime(fund.StartDate);
        }

        return new FundEntry
        {
            Code = code,
            FundId = fund.Id,
            Direction = direction,
            Kind = kind,
            Amount = amount,
            OccurredAt = origin.OccurredAt,
            Description = description,
            IdempotencyKey = origin.IdempotencyKey,
            Status = FundEntryStatus.Active,
            CreatedById = origin.CreatedById,
            CreatedAt = origin.Now,
            UpdatedAt = origin.Now,
        };
    }

    // Khác khu thì không ghi tên khu hay quỹ bên kia: quản lý khu đọc được nội dung này (mục 17.2)
    private static string IncomingDescription(Fund fromFund, Fund toFund, string? description) =>
        OptionalDescription(description) ?? (IsWithinOneProperty(fromFund, toFund) ? NameBothFunds(fromFund, toFund) : "Nhận từ nhà trọ khác");

    private static string? OptionalDescription(string? description) => NameRules.OptionalName(description, MaxDescriptionLength, "Lý do");

    private static bool IsWithinOneProperty(Fund fromFund, Fund toFund) => fromFund.PropertyId == toFund.PropertyId;

    private static string NameBothFunds(Fund fromFund, Fund toFund) => $"Chuyển từ {fromFund.Name} sang {toFund.Name}";
}

/// <summary>Ai ghi, lúc nào, theo lần gửi nào; phần giống nhau của mọi phiếu ghi tay.</summary>
/// <param name="OccurredAt">Giờ của phiếu, có thể lùi ngày nhưng không trước ngày bắt đầu của quỹ.</param>
/// <param name="Now">Giờ máy chủ lúc ghi.</param>
public sealed record FundEntryOrigin(string? IdempotencyKey, long CreatedById, DateTimeOffset OccurredAt, DateTimeOffset Now);
