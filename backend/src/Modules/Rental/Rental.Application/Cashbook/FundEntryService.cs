using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using AppManagers.Shared.Records;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Common;
using Rental.Application.Records;
using Rental.Domain.Cashbook;

namespace Rental.Application.Cashbook;

/// <summary>
/// Phiếu thu, chi, chuyển quỹ ghi tay và huỷ phiếu (PF17, PF22, PM12). Gửi lại nhiều lần chỉ ghi một phiếu. Chuyển sang quỹ
/// của khu khác chỉ cấp cao nhất làm được; với người khác thì quỹ đó như không có (mục 17.2).
/// </summary>
public sealed class FundEntryService(
    IUnitOfWork unitOfWork,
    RentalAccess access,
    ICashbookRepository cashbook,
    ILeasingRepository leasing,
    IPropertyQueries properties,
    ICashbookQueries queries,
    ICodeGenerator codeGenerator,
    ICurrentUser currentUser,
    IRentalAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    private const int DefaultPageSize = 50;
    private const int MaxPageSize = 100;

    // Trang × số dòng không vượt int
    private const int MaxPage = 1_000_000;

    public async Task<FundEntryPage> ListAsync(long propertyId, FundEntryFilter filter, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        var (from, to) = AuditLogService.TimeRangeOf(new AuditLogFilter(filter.From, filter.To, UserId: null, BeforeId: null));
        var query = new FundEntryQuery(
            propertyId,
            from,
            to,
            filter.FundId,
            filter.Kind,
            Math.Clamp(filter.Page ?? 1, 1, MaxPage),
            Math.Clamp(filter.PageSize ?? DefaultPageSize, 1, MaxPageSize));
        return await queries.ListEntriesAsync(query, cancellationToken);
    }

    public async Task<FundEntryDetail> GetAsync(long propertyId, long fundEntryId, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        var detail = await queries.FindEntryAsync(propertyId, fundEntryId, cancellationToken) ?? throw CashbookErrors.FundEntryNotFound();

        // Mục 17.2: quản lý khu không thấy gì của khu khác, kể cả tên
        return detail.IsBetweenProperties && !await access.IsSuperAdminAsync(cancellationToken)
            ? detail with { CounterpartFundName = null, CounterpartPropertyName = null, CounterpartCode = null }
            : detail;
    }

    public Task<FundEntryReference> CreateAsync(long propertyId, FundEntryInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var toPropertyId = await FindDestinationPropertyIdAsync(propertyId, input.ToFundId, transactionToken);

                // Khoá khu cũng là khoá mã chống trùng: hai lần gửi cùng phiếu chạy lần lượt, lần sau thấy phiếu đã ghi
                var properties = await access.LockAllForWriteAsync([propertyId, toPropertyId], transactionToken);

                var idempotencyKey = input.IdempotencyKey ?? "";
                IdempotencyCheck.EnsureValidKey(idempotencyKey);
                var kind = ParseManualKind(input.Kind);
                var fund = await GetFundAsync(propertyId, input.FundId, transactionToken);
                var toFund = kind == FundEntryKind.FundTransfer ? await GetFundAsync(toPropertyId, input.ToFundId, transactionToken) : null;
                var description = toFund is null
                    ? FundEntry.RequireDescription(input.Description)
                    : FundEntry.OutgoingDescription(fund, toFund, input.Description);

                var sent = new EntryContent(kind, input.Amount ?? 0, fund.Id, toFund?.Id, description, input.OccurredAt);
                if (await cashbook.FindByIdempotencyKeyAsync(propertyId, idempotencyKey, transactionToken) is { } recorded)
                {
                    await EnsureSameAsRecordedAsync(propertyId, sent, recorded, transactionToken);
                    return new FundEntryReference(recorded.Id, recorded.Code);
                }

                var now = timeProvider.GetUtcNow();
                var origin = new FundEntryOrigin(idempotencyKey, CurrentUserId(), input.OccurredAt ?? now, now);
                var entry = toFund is null
                    ? await AddSingleAsync(properties[propertyId].Code, kind, fund, sent, origin, transactionToken)
                    : await AddTransferAsync(
                        properties[propertyId].Code, fund, properties[toPropertyId].Code, toFund, sent.Amount, input.Description, origin, transactionToken);
                return new FundEntryReference(entry.Id, entry.Code);
            },
            cancellationToken);

    /// <summary>Huỷ phiếu kèm lý do; chuyển quỹ huỷ cả hai đầu, dù hai đầu ở hai khu (mục 17.9).</summary>
    public Task CancelAsync(long propertyId, long fundEntryId, string? reason, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var documentPropertyIds = await cashbook.ListPropertyIdsOfDocumentAsync(propertyId, fundEntryId, transactionToken);
                var isSuperAdmin = await access.IsSuperAdminAsync(transactionToken);
                foreach (var counterpartPropertyId in documentPropertyIds.Where(id => id != propertyId))
                {
                    if (isSuperAdmin && !await properties.ExistsAsync(counterpartPropertyId, transactionToken))
                    {
                        throw CashbookErrors.CounterpartPropertyDeleted();
                    }
                }

                await access.LockAllForWriteAsync(isSuperAdmin ? [propertyId, .. documentPropertyIds] : [propertyId], transactionToken);
                if (!isSuperAdmin && documentPropertyIds.Any(id => id != propertyId))
                {
                    throw CashbookErrors.TransferBetweenProperties();
                }

                var entries = await cashbook.ListDocumentAsync(propertyId, fundEntryId, transactionToken);
                if (entries.Count == 0)
                {
                    throw CashbookErrors.FundEntryNotFound();
                }

                if (entries[0] is { Kind: FundEntryKind.RentOut, Status: FundEntryStatus.Active })
                {
                    throw CashbookErrors.RentRefundOfMoveOut();
                }

                if (entries[0].LeaseId is { } leaseId && await leasing.IsRoomOfLeaseDeletedAsync(leaseId, transactionToken))
                {
                    throw CashbookErrors.EntryOfDeletedRoom();
                }

                await EnsureDepositNotSettledAsync(entries[0], transactionToken);
                var now = timeProvider.GetUtcNow();
                foreach (var entry in entries)
                {
                    entry.Cancel(CurrentUserId(), reason, now);
                }

                foreach (var entry in OnePerProperty(entries))
                {
                    var entryPropertyId = await GetPropertyIdAsync(entry, transactionToken);
                    auditLogger.Log(
                        entryPropertyId,
                        RentalAudit.CancelFundEntry,
                        RentalAudit.FundEntriesTable,
                        entry.Id,
                        new { Status = FundEntryStatus.Active },
                        new { entry.Code, entry.Status, entry.CancelReason });
                }
            },
            cancellationToken);

    private async Task EnsureDepositNotSettledAsync(FundEntry entry, CancellationToken cancellationToken)
    {
        if (entry is { Kind: FundEntryKind.DepositIn, Status: FundEntryStatus.Active, LeaseId: { } leaseId }
            && await leasing.SumDepositHeldAsync(leaseId, cancellationToken) < entry.Amount)
        {
            throw CashbookErrors.DepositSettled();
        }
    }

    // Nhận cọc, trả cọc, thu và trả lại tiền phòng đi kèm hợp đồng nên chỉ ghi qua LeaseFundEntryRecorder
    private static FundEntryKind ParseManualKind(string? name)
    {
        var kind = EnumNames.Parse<FundEntryKind>(name, "loại phiếu");
        return kind is FundEntryKind.OtherIn or FundEntryKind.Expense or FundEntryKind.FundTransfer
            ? kind
            : EnumNames.Parse<FundEntryKind>(null, "loại phiếu");
    }

    // Người không phải cấp cao nhất thì luôn tìm quỹ nhận trong khu mình: quỹ của khu khác sẽ báo "không có quỹ này"
    private async Task<long> FindDestinationPropertyIdAsync(long propertyId, long? toFundId, CancellationToken cancellationToken) =>
        toFundId is { } id && await access.IsSuperAdminAsync(cancellationToken)
            ? await cashbook.FindPropertyIdOfFundAsync(id, cancellationToken) ?? propertyId
            : propertyId;

    private async Task<Fund> GetFundAsync(long propertyId, long? fundId, CancellationToken cancellationToken) =>
        (fundId is { } id ? await cashbook.FindFundAsync(propertyId, id, cancellationToken) : null) ?? throw CashbookErrors.FundNotFound();

    private async Task<FundEntry> AddSingleAsync(
        string propertyCode, FundEntryKind kind, Fund fund, EntryContent content, FundEntryOrigin origin, CancellationToken cancellationToken)
    {
        var isReceipt = kind == FundEntryKind.OtherIn;
        var prefix = FundEntry.CodePrefixOf(propertyCode, isReceipt ? FundEntry.ReceiptCodeSuffix : FundEntry.PaymentCodeSuffix);
        var code = (await IssueCodesAsync([prefix], cancellationToken))[0];
        var entry = isReceipt
            ? FundEntry.CreateReceipt(code, fund, content.Amount, content.Description, origin)
            : FundEntry.CreateExpense(code, fund, content.Amount, content.Description, origin);
        cashbook.Add(entry);

        // Lưu để có id ghi vào nhật ký và trả cho app
        await unitOfWork.SaveChangesAsync(cancellationToken);
        LogCreated(fund, entry);
        return entry;
    }

    private async Task<FundEntry> AddTransferAsync(
        string fromPropertyCode,
        Fund fromFund,
        string toPropertyCode,
        Fund toFund,
        long amount,
        string? description,
        FundEntryOrigin origin,
        CancellationToken cancellationToken)
    {
        // Cùng khu: một phiếu hai dòng, chung mã. Khác khu: mỗi khu một phiếu, mã của khu đó
        string[] propertyCodes = fromPropertyCode == toPropertyCode ? [fromPropertyCode] : [fromPropertyCode, toPropertyCode];
        var codes = await IssueCodesAsync(
            [.. propertyCodes.Select(propertyCode => FundEntry.CodePrefixOf(propertyCode, FundEntry.TransferCodeSuffix))], cancellationToken);
        var (outgoing, incoming) = FundEntry.CreateTransfer(codes[0], fromFund, codes[^1], toFund, amount, description, origin);
        cashbook.Add(outgoing);
        cashbook.Add(incoming);

        // Lưu để có id rồi mới nối hai dòng với nhau
        await unitOfWork.SaveChangesAsync(cancellationToken);
        FundEntry.LinkTransfer(outgoing, incoming);
        LogCreated(fromFund, outgoing);
        if (toFund.PropertyId != fromFund.PropertyId)
        {
            LogCreated(toFund, incoming);
        }

        return outgoing;
    }

    private async Task<IReadOnlyList<string>> IssueCodesAsync(IReadOnlyList<string> prefixes, CancellationToken cancellationToken)
    {
        await codeGenerator.RegisterAsync(prefixes, cancellationToken);
        return await codeGenerator.IssueAsync(prefixes, cancellationToken);
    }

    // Nhật ký của khu nào chỉ có quỹ của khu đó (mục 17.2)
    private void LogCreated(Fund fund, FundEntry entry) =>
        auditLogger.Log(
            fund.PropertyId,
            RentalAudit.CreateFundEntry,
            RentalAudit.FundEntriesTable,
            entry.Id,
            null,
            new { entry.Code, entry.Kind, entry.Amount, FundName = fund.Name, entry.Description, entry.OccurredAt });

    private async Task EnsureSameAsRecordedAsync(
        long propertyId, EntryContent sent, FundEntry recorded, CancellationToken cancellationToken)
    {
        var document = await cashbook.ListDocumentAsync(propertyId, recorded.Id, cancellationToken);
        var recordedContent = new EntryContent(
            recorded.Kind,
            recorded.Amount,
            recorded.FundId,
            document.SingleOrDefault(entry => entry.Id == recorded.CounterpartEntryId)?.FundId,
            recorded.Description,
            // App không gửi giờ thì máy chủ tự lấy, nên không so
            sent.OccurredAt is null ? null : recorded.OccurredAt);
        IdempotencyCheck.EnsureSameContent(sent, recordedContent, recorded.Id, recorded.Code);
    }

    // Chuyển quỹ trong khu là một phiếu hai dòng cùng mã: nhật ký chỉ ghi một dòng
    private static IEnumerable<FundEntry> OnePerProperty(IReadOnlyList<FundEntry> entries) => entries.DistinctBy(entry => entry.Code);

    private async Task<long> GetPropertyIdAsync(FundEntry entry, CancellationToken cancellationToken) =>
        await cashbook.FindPropertyIdOfFundAsync(entry.FundId, cancellationToken)
            ?? throw new InvalidOperationException("Phiếu quỹ trỏ tới quỹ không có.");

    private long CurrentUserId() =>
        currentUser.UserId ?? throw new InvalidOperationException("Phiếu quỹ chỉ tạo, huỷ từ app khi đã đăng nhập.");

    private sealed record EntryContent(
        FundEntryKind Kind, long Amount, long FundId, long? ToFundId, string Description, DateTimeOffset? OccurredAt);
}
