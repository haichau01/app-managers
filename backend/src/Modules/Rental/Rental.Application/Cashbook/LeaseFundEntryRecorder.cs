using AppManagers.Shared.Abstractions;
using Rental.Application.Abstractions;
using Rental.Application.Records;
using Rental.Domain.Cashbook;
using Rental.Domain.Properties;

namespace Rental.Application.Cashbook;

/// <summary>
/// Ghi phiếu quỹ của một hợp đồng (nhận cọc, thu tiền phòng, trả cọc, trả lại tiền phòng) vào quỹ của khu. Gọi trong transaction, sau khi đã khoá khu và tìm mã
/// chống trùng.
/// </summary>
public sealed class LeaseFundEntryRecorder(
    IUnitOfWork unitOfWork,
    ICashbookRepository cashbook,
    ICodeGenerator codeGenerator,
    ICurrentUser currentUser,
    IRentalAuditLogger auditLogger)
{
    /// <param name="codeSuffix">PT với phiếu thu, PC với phiếu chi.</param>
    /// <param name="idempotencyKey">Null với phiếu Trả lại tiền phòng: ghi cùng lần trả phòng, đã có mã của lần đó.</param>
    /// <param name="occurredAt">Giờ nhận, trả tiền khi ghi lùi ngày; null là bây giờ.</param>
    /// <param name="createEntry">Tạo phiếu từ mã phiếu và quỹ đã chọn.</param>
    public async Task<FundEntry> RecordAsync(
        Property property,
        long? fundId,
        string codeSuffix,
        string? idempotencyKey,
        DateTimeOffset? occurredAt,
        DateTimeOffset now,
        Func<string, Fund, FundEntryOrigin, FundEntry> createEntry,
        CancellationToken cancellationToken)
    {
        var fund = (fundId is { } id ? await cashbook.FindFundAsync(property.Id, id, cancellationToken) : null) ?? throw CashbookErrors.FundNotFound();
        string[] prefixes = [FundEntry.CodePrefixOf(property.Code, codeSuffix)];
        await codeGenerator.RegisterAsync(prefixes, cancellationToken);
        var code = (await codeGenerator.IssueAsync(prefixes, cancellationToken))[0];
        var entry = createEntry(code, fund, new FundEntryOrigin(idempotencyKey, CurrentUserId(), occurredAt ?? now, now));
        cashbook.Add(entry);

        // Lưu để có id ghi vào nhật ký và trả cho app
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var values = new { entry.Code, entry.Kind, entry.Amount, FundName = fund.Name, entry.Description, entry.OccurredAt };
        auditLogger.Log(property.Id, RentalAudit.CreateFundEntry, RentalAudit.FundEntriesTable, entry.Id, null, values);
        return entry;
    }

    /// <summary>Huỷ phiếu cùng lúc với việc của hợp đồng: xoá hợp đồng, huỷ trả phòng.</summary>
    public void Cancel(Property property, FundEntry entry, string? reason, DateTimeOffset now)
    {
        entry.Cancel(CurrentUserId(), reason, now);
        auditLogger.Log(
            property.Id,
            RentalAudit.CancelFundEntry,
            RentalAudit.FundEntriesTable,
            entry.Id,
            new { Status = FundEntryStatus.Active },
            new { entry.Code, entry.Status, entry.CancelReason });
    }

    private long CurrentUserId() =>
        currentUser.UserId ?? throw new InvalidOperationException("Phiếu quỹ của hợp đồng chỉ tạo từ app khi đã đăng nhập.");
}
