using AppManagers.Shared.Abstractions;

namespace CarWash.Application.Cashbook;

/// <summary>Mục 9.5: hình thức Tiền mặt, Chuyển khoản; quỹ Tiền mặt và tài khoản Ngân hàng để thu được ngay.</summary>
public sealed class CashbookInitialDataSeeder(DefaultPaymentMethods defaultPaymentMethods) : IInitialDataSeeder
{
    public Task SeedAsync(CancellationToken cancellationToken) => defaultPaymentMethods.EnsureWithinTransactionAsync(cancellationToken);
}
