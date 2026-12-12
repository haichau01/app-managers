using AppManagers.Shared.Abstractions;
using Rental.Application.Abstractions;
using Rental.Application.Records;
using Rental.Domain.Cashbook;
using Rental.Domain.Properties;

namespace Rental.Application.Cashbook;

/// <summary>
/// Ghi phiếu thu của một hợp đồng (nhận cọc, thu tiền phòng) vào quỹ của khu. Gọi trong transaction, sau khi đã khoá khu và tìm mã
/// chống trùng.
/// </summary>
public sealed class LeaseReceiptRecorder(
    IUnitOfWork unitOfWork,
    ICashbookRepository cashbook,
    ICodeGenerator codeGenerator,
    ICurrentUser currentUser,
    IRentalAuditLogger auditLogger)
{
    /// <param name="createReceipt">Tạo phiếu từ mã phiếu và quỹ nhận tiền.</param>
    public async Task<FundEntry> RecordAsync(
        Property property,
        long? fundId,
        string idempotencyKey,
        DateTimeOffset now,
        Func<string, Fund, FundEntryOrigin, FundEntry> createReceipt,
        CancellationToken cancellationToken)
    {
        var fund = (fundId is { } id ? await cashbook.FindFundAsync(property.Id, id, cancellationToken) : null) ?? throw CashbookErrors.FundNotFound();
        string[] prefixes = [FundEntry.CodePrefixOf(property.Code, FundEntry.ReceiptCodeSuffix)];
        await codeGenerator.RegisterAsync(prefixes, cancellationToken);
        var code = (await codeGenerator.IssueAsync(prefixes, cancellationToken))[0];
        var entry = createReceipt(code, fund, new FundEntryOrigin(idempotencyKey, CurrentUserId(), now, now));
        cashbook.Add(entry);

        // Lưu để có id ghi vào nhật ký và trả cho app
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var values = new { entry.Code, entry.Kind, entry.Amount, FundName = fund.Name, entry.Description, entry.OccurredAt };
        auditLogger.Log(property.Id, RentalAudit.CreateFundEntry, RentalAudit.FundEntriesTable, entry.Id, null, values);
        return entry;
    }

    private long CurrentUserId() =>
        currentUser.UserId ?? throw new InvalidOperationException("Phiếu thu của hợp đồng chỉ tạo từ app khi đã đăng nhập.");
}
