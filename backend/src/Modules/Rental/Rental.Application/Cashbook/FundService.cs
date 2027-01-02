using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Records;
using Rental.Domain.Cashbook;

namespace Rental.Application.Cashbook;

/// <summary>Quỹ tiền mặt và tài khoản ngân hàng của một khu (PF22; PM12, PM16).</summary>
public sealed class FundService(
    IUnitOfWork unitOfWork,
    RentalAccess access,
    ICashbookRepository cashbook,
    ICashbookQueries queries,
    IRentalAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<FundView>> ListAsync(long propertyId, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        return await queries.ListFundsAsync(propertyId, cancellationToken);
    }

    /// <summary>Thêm tài khoản ngân hàng; quỹ tiền mặt tạo cùng khu nên không thêm ở đây.</summary>
    /// <returns>Id của tài khoản mới.</returns>
    public Task<long> CreateBankAccountAsync(long propertyId, FundInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var now = timeProvider.GetUtcNow();
                var startDate = input.StartDate ?? VietnamClock.DateOf(now);
                var fund = Fund.CreateBankAccount(propertyId, input.Name ?? "", input.BankName, input.AccountNumber, startDate, now);
                fund.SetOpening(input.OpeningBalance ?? 0, startDate, firstEntryDate: null, now);
                cashbook.Add(fund);

                // Lưu để có id ghi vào nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                auditLogger.Log(propertyId, RentalAudit.CreateFund, RentalAudit.FundsTable, fund.Id, null, FundValues.Of(fund));
                return fund.Id;
            },
            cancellationToken);

    /// <summary>Quỹ tiền mặt chỉ đổi được số dư ban đầu và ngày bắt đầu; các ô khác bỏ qua.</summary>
    public Task UpdateAsync(long propertyId, long fundId, FundInput input, bool isActive, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var fund = await cashbook.FindFundAsync(propertyId, fundId, transactionToken) ?? throw CashbookErrors.FundNotFound();
                var before = FundValues.Of(fund);
                var now = timeProvider.GetUtcNow();

                if (fund.IsBankAccount)
                {
                    fund.UpdateBankAccount(input.Name ?? "", input.BankName, input.AccountNumber, isActive, now);
                }

                // Thiếu số dư hay ngày thì giữ số cũ, không đưa về 0
                var firstEntryTime = await cashbook.FindFirstEntryTimeAsync(fundId, transactionToken);
                fund.SetOpening(
                    input.OpeningBalance ?? fund.OpeningBalance,
                    input.StartDate ?? fund.StartDate,
                    firstEntryTime is { } time ? VietnamClock.DateOf(time) : null,
                    now);

                var after = FundValues.Of(fund);
                if (before != after)
                {
                    auditLogger.Log(propertyId, RentalAudit.UpdateFund, RentalAudit.FundsTable, fundId, before, after);
                }
            },
            cancellationToken);

    private sealed record FundValues(
        string Name, string? BankName, string? AccountNumber, long OpeningBalance, DateOnly StartDate, bool IsActive)
    {
        public static FundValues Of(Fund fund) =>
            new(fund.Name, fund.BankName, fund.AccountNumber, fund.OpeningBalance, fund.StartDate, fund.IsActive);
    }
}

/// <param name="StartDate">Ngày tiền trong quỹ đúng bằng số dư ban đầu. Trống khi thêm mới là hôm nay.</param>
public sealed record FundInput(string? Name, string? BankName, string? AccountNumber, long? OpeningBalance, DateOnly? StartDate);

/// <param name="Kind">CASH hoặc BANK_ACCOUNT.</param>
/// <param name="Balance">Số dư hiện tại: số dư ban đầu cộng thu, trừ chi, không tính phiếu huỷ.</param>
/// <param name="IsDeleted">Đã xoá (PF26) nhưng còn lệch khác 0, nên vẫn hiện để tổng quỹ đúng; không chọn, không sửa được.</param>
public sealed record FundView(
    long Id,
    string Name,
    string Kind,
    string? BankName,
    string? AccountNumber,
    bool IsActive,
    long OpeningBalance,
    DateOnly StartDate,
    long Balance,
    bool IsDeleted);
