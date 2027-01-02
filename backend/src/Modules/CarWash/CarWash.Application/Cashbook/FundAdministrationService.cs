using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;

namespace CarWash.Application.Cashbook;

/// <summary>Chủ tiệm quản lý tài khoản nhận tiền (F17; form ở M20) và số dư ban đầu, ngày bắt đầu của quỹ (M13).</summary>
public sealed class FundAdministrationService(
    IUnitOfWork unitOfWork,
    CashbookSettingsLock settingsLock,
    IFundRepository funds,
    ICashbookQueries cashbookQueries,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public async Task<IReadOnlyList<FundSummary>> ListAsync(CancellationToken cancellationToken) =>
        [.. (await cashbookQueries.ListFundsAsync(CurrentBusinessLine, cancellationToken)).Where(fund => !fund.IsDeleted)];

    /// <returns>Id của tài khoản mới.</returns>
    public Task<long> CreateBankAccountAsync(BankAccountInput input, bool makeDefault, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var details = input.ToDetails();
                var settings = await settingsLock.LockAsync(CurrentBusinessLine, transactionToken);
                var now = timeProvider.GetUtcNow();
                var account = settings.AddBankAccount(details, VietnamClock.DateOf(now), now);
                funds.Add(account);

                // Lưu để có id ghi vào nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                if (makeDefault)
                {
                    await SetDefaultAsync(settings, account, now, transactionToken);
                }

                auditLogger.Log(CashbookAudit.CreateFundAction, CashbookAudit.FundsTable, account.Id, null, AuditSnapshot.Of(account));
                return account.Id;
            },
            cancellationToken);

    public Task UpdateBankAccountAsync(long fundId, BankAccountInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var details = input.ToDetails();
                var settings = await settingsLock.LockAsync(CurrentBusinessLine, transactionToken);
                var account = settings.GetBankAccount(fundId);
                var before = AuditSnapshot.Of(account);

                settings.UpdateBankAccount(fundId, details, timeProvider.GetUtcNow());

                LogIfChanged(account.Id, before, AuditSnapshot.Of(account));
            },
            cancellationToken);

    /// <summary>Tài khoản cũ hết là mặc định; nhật ký chỉ ghi tài khoản được bấm.</summary>
    public Task SetDefaultAsync(long fundId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var settings = await settingsLock.LockAsync(CurrentBusinessLine, transactionToken);
                var account = settings.GetBankAccount(fundId);
                var before = AuditSnapshot.Of(account);

                await SetDefaultAsync(settings, account, timeProvider.GetUtcNow(), transactionToken);

                LogIfChanged(account.Id, before, AuditSnapshot.Of(account));
            },
            cancellationToken);

    /// <summary>
    /// Số dư ban đầu và ngày bắt đầu của quỹ tiền mặt hoặc tài khoản (M13, F28). Mọi số dư sau ngày bắt đầu đổi theo, nên
    /// ghi nhật ký. Lấy khoá cài đặt quỹ như các việc sửa quỹ khác.
    /// </summary>
    public Task SetOpeningAsync(long fundId, long openingBalance, DateOnly startDate, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var settings = await settingsLock.LockAsync(CurrentBusinessLine, transactionToken);
                var fund = settings.GetFund(fundId);
                var before = AuditSnapshot.Of(fund);
                var firstEntryTime = await cashbookQueries.FirstEntryTimeAsync(fundId, transactionToken);
                var now = timeProvider.GetUtcNow();

                settings.SetOpening(
                    fundId,
                    openingBalance,
                    startDate,
                    VietnamClock.DateOf(now),
                    firstEntryTime is { } time ? VietnamClock.DateOf(time) : null,
                    now);

                LogIfChanged(fund.Id, before, AuditSnapshot.Of(fund));
            },
            cancellationToken);

    public Task DeactivateAsync(long fundId, CancellationToken cancellationToken) =>
        ChangeAsync(fundId, (settings, now) => settings.DeactivateAccount(fundId, now), cancellationToken);

    public Task ActivateAsync(long fundId, CancellationToken cancellationToken) =>
        ChangeAsync(fundId, (settings, now) => settings.ActivateAccount(fundId, now), cancellationToken);

    private async Task SetDefaultAsync(CashbookSettings settings, Fund account, DateTimeOffset now, CancellationToken transactionToken)
    {
        if (!settings.ReleaseDefaultFor(account, now))
        {
            return;
        }

        // Chỉ mục "một mặc định" kiểm tra từng dòng: bỏ mặc định cũ xuống trước rồi mới đặt mặc định mới
        await unitOfWork.SaveChangesAsync(transactionToken);
        settings.MakeDefaultAccount(account, now);
    }

    private Task ChangeAsync(long fundId, Func<CashbookSettings, DateTimeOffset, bool> change, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var settings = await settingsLock.LockAsync(CurrentBusinessLine, transactionToken);
                var account = settings.GetBankAccount(fundId);
                var before = AuditSnapshot.Of(account);

                change(settings, timeProvider.GetUtcNow());

                LogIfChanged(account.Id, before, AuditSnapshot.Of(account));
            },
            cancellationToken);

    // Bấm lại khi máy khác đã đổi trước: không có gì đổi thì không ghi nhật ký
    private void LogIfChanged(long fundId, AuditSnapshot before, AuditSnapshot after)
    {
        if (before != after)
        {
            auditLogger.Log(CashbookAudit.UpdateFundAction, CashbookAudit.FundsTable, fundId, before, after);
        }
    }

    private sealed record AuditSnapshot(
        string Name,
        string? BankName,
        string? AccountNumber,
        bool IsDefault,
        bool IsActive,
        long OpeningBalance,
        DateOnly StartDate)
    {
        public static AuditSnapshot Of(Fund fund) =>
            new(fund.Name, fund.BankName, fund.AccountNumber, fund.IsDefault, fund.IsActive, fund.OpeningBalance, fund.StartDate);
    }
}
