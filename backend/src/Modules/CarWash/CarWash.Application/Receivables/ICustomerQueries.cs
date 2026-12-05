using CarWash.Domain.Common;

namespace CarWash.Application.Receivables;

/// <summary>Phần đọc của khách hàng. Không theo dõi để sửa.</summary>
public interface ICustomerQueries
{
    /// <summary>
    /// Khách của mảng, theo tên. <paramref name="search"/> tìm trong tên không dấu, số điện thoại và biển số (F40);
    /// trống thì lấy tất cả.
    /// </summary>
    Task<IReadOnlyList<CustomerSummary>> ListAsync(BusinessLine businessLine, string? search, CancellationToken cancellationToken);

    Task<CustomerSummary?> FindAsync(long customerId, CancellationToken cancellationToken);
}
