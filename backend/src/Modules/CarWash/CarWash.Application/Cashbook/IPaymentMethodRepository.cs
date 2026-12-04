using CarWash.Domain.Cashbook;

namespace CarWash.Application.Cashbook;

public interface IPaymentMethodRepository
{
    void Add(PaymentMethod paymentMethod);
}
