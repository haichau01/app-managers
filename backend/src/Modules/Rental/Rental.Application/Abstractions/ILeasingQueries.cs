using Rental.Application.Access;
using Rental.Application.Leasing;
using Rental.Domain.Leasing;

namespace Rental.Application.Abstractions;

/// <summary>Phần đọc của khách thuê, hợp đồng; không kiểm tra quyền, use case kiểm tra trước bằng <see cref="RentalAccess"/>.</summary>
public interface ILeasingQueries
{
    /// <summary>Theo tên; không có số CCCD, không nạp ảnh (mục 17.8).</summary>
    Task<IReadOnlyList<TenantSummary>> ListTenantsAsync(long propertyId, CancellationToken cancellationToken);

    Task<TenantDetail?> FindTenantAsync(long propertyId, long tenantId, CancellationToken cancellationToken);

    /// <summary>Nơi duy nhất đọc nội dung ảnh để trả ra (L9).</summary>
    Task<TenantDocumentFile?> FindDocumentAsync(long propertyId, long tenantId, DocumentSide side, CancellationToken cancellationToken);

    /// <summary>Hợp đồng còn hiệu lực của phòng; null khi phòng trống.</summary>
    Task<LeaseView?> FindCurrentLeaseAsync(long roomId, CancellationToken cancellationToken);

    /// <summary>Các lần thuê đã kết thúc của phòng, mới nhất trước, tối đa 10.</summary>
    Task<IReadOnlyList<PastLeaseView>> ListPastLeasesAsync(long roomId, CancellationToken cancellationToken);
}
