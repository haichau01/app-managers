using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using CarWash.Application.Abstractions;
using CarWash.Application.Common;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;

namespace CarWash.Application.Cashbook;

/// <summary>
/// Phiếu thu, chi, chuyển quỹ tạo tay ở M14 và huỷ phiếu (F27, F28; chỉ chủ tiệm, Api kiểm tra vai trò). Bấm hoặc gửi lại
/// nhiều lần chỉ ghi một phiếu (NT19).
/// </summary>
public sealed class ManualFundEntryService(
    IUnitOfWork unitOfWork,
    IRowLocks rowLocks,
    ICarWashRowLocks carWashLocks,
    CashbookSettingsLock settingsLock,
    IFundEntryRepository fundEntries,
    IExpenseTypeRepository expenseTypes,
    ICodeGenerator codeGenerator,
    ICurrentUser currentUser,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    private const string IdempotencyScope = "car-wash.fund-entry";
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public Task<ManualFundEntryResult> CreateAsync(ManualFundEntryInput input, CancellationToken cancellationToken)
    {
        IdempotencyCheck.EnsureValidKey(input.IdempotencyKey);
        var kind = FundEntryKinds.ToDomain(input.Kind);

        return unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await rowLocks.LockIdempotencyKeyAsync(IdempotencyScope, input.IdempotencyKey, transactionToken);

                // Khoá cài đặt quỹ để không chạy đua với việc đổi ngày bắt đầu của quỹ (M13): phiếu ghi lùi ngày phải
                // không trước ngày bắt đầu, và ngày bắt đầu phải không sau giao dịch đầu tiên
                var settings = await settingsLock.LockAsync(CurrentBusinessLine, transactionToken);
                var fund = settings.GetFund(input.FundId);
                var toFund = kind == FundEntryKind.FundTransfer ? settings.GetFund(input.ToFundId ?? throw CashbookErrors.FundNotFound()) : null;
                var expenseType = await FindExpenseTypeAsync(input.ExpenseTypeId, transactionToken);
                var sent = SentContent(kind, input, fund, toFund, expenseType);

                var recorded = await fundEntries.ListByIdempotencyKeyAsync(input.IdempotencyKey, transactionToken);
                if (recorded.Count > 0)
                {
                    return Replay(sent, recorded);
                }

                var now = timeProvider.GetUtcNow();
                var userId = CurrentUserId();
                var occurredAt = input.OccurredAt ?? now;
                var codes = await codeGenerator.IssueAsync([CodePrefix(kind)], transactionToken);
                IReadOnlyList<FundEntry> entries = kind switch
                {
                    FundEntryKind.OtherIn =>
                        [FundEntry.ManualReceipt(codes[0], fund, input.Amount, sent.Description, input.IdempotencyKey, userId, occurredAt, now)],
                    FundEntryKind.OtherOut =>
                        [FundEntry.ManualPayment(codes[0], fund, input.Amount, expenseType, input.Description, input.IdempotencyKey, userId, occurredAt, now)],
                    _ => FundEntry.ManualTransfer(codes[0], fund, toFund!, input.Amount, input.Description, input.IdempotencyKey, userId, occurredAt, now),
                };
                foreach (var entry in entries)
                {
                    fundEntries.Add(entry);
                }

                // Lưu để có id ghi vào nhật ký và trả cho app
                await unitOfWork.SaveChangesAsync(transactionToken);
                var first = entries[0];
                auditLogger.Log(
                    CashbookAudit.CreateFundEntryAction,
                    CashbookAudit.FundEntriesTable,
                    first.Id,
                    null,
                    new { first.Code, Kind = input.Kind, first.Amount, FundId = fund.Id, ToFundId = toFund?.Id, ExpenseType = expenseType?.Name, first.Description, first.OccurredAt });
                return new ManualFundEntryResult(first.Id, first.Code);
            },
            cancellationToken);
    }

    /// <summary>Huỷ phiếu tay kèm lý do; chuyển quỹ huỷ cả hai đầu (6.1 quy tắc 18). Hai máy cùng huỷ: chỉ huỷ một lần (N33).</summary>
    public Task CancelAsync(long fundEntryId, string reason, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Mã và loại phiếu không đổi nên đọc trước khi khoá được; khoá xong mới đọc trạng thái
                var ids = await fundEntries.ListDocumentEntryIdsAsync(fundEntryId, transactionToken);
                if (ids.Count == 0)
                {
                    throw CashbookErrors.FundEntryNotFound();
                }

                await carWashLocks.LockFundEntriesAsync(ids, transactionToken);
                var entries = await fundEntries.ListForChangeAsync(ids, transactionToken);
                var now = timeProvider.GetUtcNow();
                var userId = CurrentUserId();
                foreach (var entry in entries)
                {
                    entry.Cancel(userId, reason, now);
                }

                var first = entries[0];
                auditLogger.Log(
                    CashbookAudit.CancelFundEntryAction,
                    CashbookAudit.FundEntriesTable,
                    first.Id,
                    new { Status = DocumentStatuses.Active },
                    new { first.Code, Status = DocumentStatuses.Cancelled, first.CancelReason });
            },
            cancellationToken);

    private static string CodePrefix(FundEntryKind kind) => kind switch
    {
        FundEntryKind.OtherIn => FundEntry.ReceiptCodePrefix,
        FundEntryKind.OtherOut => FundEntry.PaymentVoucherCodePrefix,
        _ => FundEntry.TransferCodePrefix,
    };

    // Chuẩn hoá như lúc ghi; giờ chỉ so khi app gửi giờ, vì thiếu thì máy chủ tự lấy
    private static EntryContent SentContent(FundEntryKind kind, ManualFundEntryInput input, Fund fund, Fund? toFund, ExpenseType? expenseType)
    {
        var description = toFund is null
            ? FundEntry.PaymentDescription(expenseType, input.Description)
            : FundEntry.TransferDescription(fund, toFund, input.Description);
        return new EntryContent(kind, input.Amount, fund.Id, toFund?.Id, expenseType?.Id, description, input.OccurredAt);
    }

    private static ManualFundEntryResult Replay(EntryContent sent, IReadOnlyList<FundEntry> recorded)
    {
        // Chuyển quỹ: dòng chi là quỹ đi, dòng thu là quỹ đến
        var first = recorded.FirstOrDefault(entry => entry.Direction == FundDirection.Out) ?? recorded[0];
        var toFundId = first.Kind == FundEntryKind.FundTransfer
            ? recorded.Single(entry => entry.Direction == FundDirection.In).FundId
            : (long?)null;
        var recordedContent = new EntryContent(
            first.Kind,
            first.Amount,
            first.FundId,
            toFundId,
            first.ExpenseTypeId,
            first.Description,
            sent.OccurredAt is null ? null : first.OccurredAt);

        IdempotencyCheck.EnsureSameContent(sent, recordedContent, first.Id, first.Code);
        return new ManualFundEntryResult(first.Id, first.Code);
    }

    private async Task<ExpenseType?> FindExpenseTypeAsync(long? expenseTypeId, CancellationToken transactionToken) =>
        expenseTypeId is { } id
            ? await expenseTypes.FindForChangeAsync(id, transactionToken) ?? throw CashbookErrors.ExpenseTypeNotFound()
            : null;

    private long CurrentUserId() =>
        currentUser.UserId ?? throw new InvalidOperationException("Phiếu quỹ chỉ tạo, huỷ từ app khi đã đăng nhập.");

    private sealed record EntryContent(FundEntryKind Kind, long Amount, long FundId, long? ToFundId, long? ExpenseTypeId, string Description, DateTimeOffset? OccurredAt);
}
