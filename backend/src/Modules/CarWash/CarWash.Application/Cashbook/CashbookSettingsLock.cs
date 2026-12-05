using AppManagers.Shared.Abstractions;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;

namespace CarWash.Application.Cashbook;

/// <summary>
/// Một khoá cho mọi quỹ và hình thức thanh toán của mảng, lấy trước khi đọc để ghi. Quy tắc "một tài khoản mặc định",
/// "không trùng tên", "còn ít nhất một hình thức" phải đọc bản ghi khác: không khoá thì hai máy cùng đặt mặc định thì
/// cả hai cùng qua. Cài đặt sửa ít nên chờ nhau không đáng kể.
/// </summary>
public sealed class CashbookSettingsLock(IRowLocks rowLocks, IFundRepository funds, IPaymentMethodRepository paymentMethods)
{
    private const string SettingsLockScope = "car-wash.cashbook-settings";

    /// <summary>Phải gọi trong <see cref="IUnitOfWork.RunInTransactionAsync{TResult}"/>; khoá giữ đến hết transaction.</summary>
    public async Task<CashbookSettings> LockAsync(BusinessLine businessLine, CancellationToken transactionToken)
    {
        await rowLocks.LockNamedAsync(SettingsLockScope, businessLine.ToString(), transactionToken);
        return new CashbookSettings(
            await funds.ListForChangeAsync(businessLine, transactionToken),
            await paymentMethods.ListForChangeAsync(transactionToken));
    }
}
