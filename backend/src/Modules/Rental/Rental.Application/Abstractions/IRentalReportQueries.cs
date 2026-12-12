using Rental.Application.Access;
using Rental.Application.Reports;
using Rental.Domain.Billing;

namespace Rental.Application.Abstractions;

/// <summary>Phần đọc của báo cáo khu; không kiểm tra quyền, use case kiểm tra trước bằng <see cref="RentalAccess"/>.</summary>
public interface IRentalReportQueries
{
    /// <summary>Một truy vấn cho cả báo cáo khu và tổng các khu, để hai nơi luôn cùng số.</summary>
    /// <param name="propertyId">Null là mọi khu.</param>
    Task<IReadOnlyList<PropertyReport>> ListReportsAsync(long? propertyId, BillingPeriod period, CancellationToken cancellationToken);

    Task<IReadOnlyList<IndebtedRoom>> ListIndebtedRoomsAsync(long propertyId, CancellationToken cancellationToken);
}
