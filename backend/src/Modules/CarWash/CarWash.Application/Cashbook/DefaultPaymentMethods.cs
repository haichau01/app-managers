using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;

namespace CarWash.Application.Cashbook;

/// <summary>
/// Hình thức Tiền mặt, Chuyển khoản cùng hai quỹ nhận tiền (mục 9.5). Tiệm không tạo bằng lệnh init thì không có dữ liệu ban đầu và
/// không thanh toán được đơn nào, nên lúc cần tới mà chưa có hình thức nào thì tạo luôn.
/// </summary>
public sealed class DefaultPaymentMethods(
    IUnitOfWork unitOfWork,
    CashbookSettingsLock settingsLock,
    IFundRepository funds,
    IPaymentMethodRepository paymentMethods,
    TimeProvider timeProvider)
{
    private const string CashName = "Tiền mặt";
    private const string BankTransferName = "Chuyển khoản";

    // Chủ tiệm sửa tên, số tài khoản sau ở Cài đặt
    private const string BankAccountName = "Ngân hàng";

    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public Task EnsureAsync(CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await EnsureWithinTransactionAsync(transactionToken);
                return true;
            },
            cancellationToken);

    /// <summary>Phải gọi trong transaction. Đã có hình thức nào thì không làm gì.</summary>
    internal async Task EnsureWithinTransactionAsync(CancellationToken transactionToken)
    {
        // Khoá rồi mới xem: hai máy cùng mở màn thanh toán không tạo hai bộ
        var settings = await settingsLock.LockAsync(CurrentBusinessLine, transactionToken);
        if (settings.HasPaymentMethods)
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        var today = VietnamClock.DateOf(now);
        var cashFund = settings.FindCashFund();
        if (cashFund is null)
        {
            cashFund = Fund.CreateCash(CashName, today, now);
            funds.Add(cashFund);
        }

        if (!settings.HasBankAccounts)
        {
            var account = settings.AddBankAccount(BankAccountDetails.Create(BankAccountName, bankName: null, accountNumber: null), today, now);
            settings.MakeDefaultAccount(account, now);
            funds.Add(account);
        }

        // Lưu để có id quỹ cho hình thức Tiền mặt
        await unitOfWork.SaveChangesAsync(transactionToken);
        paymentMethods.Add(PaymentMethod.Create(CashName, PaymentMethodKind.Cash, cashFund.Id, sortOrder: 1, now));

        // Để trống quỹ mặc định: dùng tài khoản mặc định lúc thu (mục 9.3)
        paymentMethods.Add(PaymentMethod.Create(BankTransferName, PaymentMethodKind.BankTransfer, defaultFundId: null, sortOrder: 2, now));
    }
}
