using CarWash.Domain.Receivables;

namespace CarWash.Application.Receivables;

public interface ICustomerRepository
{
    /// <summary>Có theo dõi để sửa. Gọi sau khi đã khoá khách (<see cref="Abstractions.ICarWashRowLocks.LockCustomerAsync"/>).</summary>
    Task<Customer?> FindForChangeAsync(long customerId, CancellationToken cancellationToken);

    void Add(Customer customer);
}
