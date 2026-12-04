using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using CarWash.Domain.Cashbook;

namespace CarWash.Application.Cashbook;

/// <summary>Mục 9.5: hình thức Tiền mặt, Chuyển khoản; một quỹ Tiền mặt. Chưa có tài khoản, chủ tiệm tự thêm.</summary>
public sealed class CashbookInitialDataSeeder(
    IFundRepository funds,
    IPaymentMethodRepository paymentMethods,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IInitialDataSeeder
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var cashFund = Fund.CreateCash("Tiền mặt", VietnamClock.DateOf(now), now);
        funds.Add(cashFund);

        // Lưu để có id quỹ cho hình thức Tiền mặt
        await unitOfWork.SaveChangesAsync(cancellationToken);

        paymentMethods.Add(PaymentMethod.Create("Tiền mặt", PaymentMethodKind.Cash, cashFund.Id, sortOrder: 1, now));
        // Để trống quỹ mặc định: dùng tài khoản mặc định khi chủ tiệm thêm tài khoản (mục 9.3)
        paymentMethods.Add(PaymentMethod.Create("Chuyển khoản", PaymentMethodKind.BankTransfer, defaultFundId: null, sortOrder: 2, now));
    }
}
