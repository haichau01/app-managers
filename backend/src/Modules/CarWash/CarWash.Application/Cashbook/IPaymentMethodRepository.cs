using CarWash.Domain.Cashbook;

namespace CarWash.Application.Cashbook;

public interface IPaymentMethodRepository
{
    /// <summary>Mọi hình thức thanh toán, có theo dõi để sửa. Gọi sau khi đã khoá cài đặt quỹ.</summary>
    Task<IReadOnlyList<PaymentMethod>> ListForChangeAsync(CancellationToken cancellationToken);

    void Add(PaymentMethod paymentMethod);
}
