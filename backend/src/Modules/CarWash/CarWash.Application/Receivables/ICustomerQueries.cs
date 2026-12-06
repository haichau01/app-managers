using CarWash.Application.Common;
using CarWash.Domain.Common;

namespace CarWash.Application.Receivables;

/// <summary>Phần đọc của khách hàng và công nợ. Không theo dõi để sửa.</summary>
public interface ICustomerQueries
{
    /// <summary>
    /// Khách của mảng theo tên, theo trang (từ 1). <paramref name="search"/> tìm trong tên không dấu, số điện thoại và biển số
    /// (F40); trống thì lấy tất cả. <paramref name="filter"/> là <see cref="CustomerFilters"/>. Chưa có tổng nợ.
    /// </summary>
    Task<CustomerListPage> ListAsync(BusinessLine businessLine, string? search, string filter, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Khách còn nợ của mảng theo tên như M21, tại lúc gọi (mục 10.6).</summary>
    Task<IReadOnlyList<Debtor>> ListDebtorsAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    /// <summary>Tổng nợ của mọi khách trong mảng (M21).</summary>
    Task<long> TotalDebtAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    Task<CustomerDetail?> FindAsync(long customerId, CancellationToken cancellationToken);

    /// <summary>Khách của mảng có đúng số điện thoại này, trừ <paramref name="exceptCustomerId"/>.</summary>
    Task<IReadOnlyList<PhoneMatch>> ListPhoneMatchesAsync(
        BusinessLine businessLine,
        string phone,
        long? exceptCustomerId,
        CancellationToken cancellationToken);
}
