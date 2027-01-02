using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace Rental.Application.Abstractions;

/// <summary>Nạp để ghi khách thuê, hợp đồng; gọi sau khi đã khoá khu. Phần đọc ở <see cref="ILeasingQueries"/>.</summary>
public interface ILeasingRepository
{
    /// <summary>Khách của đúng khu này; khách của khu khác thì như không có.</summary>
    Task<Tenant?> FindTenantAsync(long propertyId, long tenantId, CancellationToken cancellationToken);

    Task<TenantDocument?> FindDocumentAsync(long tenantId, DocumentSide side, CancellationToken cancellationToken);

    Task<IReadOnlyList<TenantDocument>> ListDocumentsAsync(long tenantId, CancellationToken cancellationToken);

    /// <summary>Là khách chính hoặc người ở cùng của một hợp đồng còn hiệu lực.</summary>
    Task<bool> IsInRoomAsync(long tenantId, CancellationToken cancellationToken);

    /// <summary>Hợp đồng còn hiệu lực của đúng khu này, kèm phòng.</summary>
    Task<(Lease Lease, Room Room)?> FindActiveLeaseAsync(long propertyId, long leaseId, CancellationToken cancellationToken);

    /// <summary>Hợp đồng của đúng khu này, kể cả đã kết thúc, kèm phòng; hợp đồng đã xoá, phòng đã xoá thì như không có.</summary>
    Task<(Lease Lease, Room Room)?> FindLeaseAsync(long propertyId, long leaseId, CancellationToken cancellationToken);

    Task<bool> IsRoomOfLeaseDeletedAsync(long leaseId, CancellationToken cancellationToken);

    /// <summary>Phòng đã có hợp đồng tạo sau hợp đồng này, không tính hợp đồng đã xoá.</summary>
    Task<bool> HasNewerLeaseAsync(Lease lease, CancellationToken cancellationToken);

    /// <summary>Còn phiếu chi Trả cọc chưa huỷ của hợp đồng.</summary>
    Task<bool> HasActiveDepositRefundAsync(long leaseId, CancellationToken cancellationToken);

    Task<Tenant?> FindTenantByIdempotencyKeyAsync(long propertyId, string idempotencyKey, CancellationToken cancellationToken);

    Task<Lease?> FindLeaseByIdempotencyKeyAsync(long propertyId, string idempotencyKey, CancellationToken cancellationToken);

    /// <summary>Người ở cùng, không có khách chính.</summary>
    Task<IReadOnlyList<LeaseOccupant>> ListOccupantsAsync(long leaseId, CancellationToken cancellationToken);

    Task<IReadOnlyList<LeaseServiceFee>> ListLeaseServiceFeesAsync(long leaseId, CancellationToken cancellationToken);

    /// <summary>Mọi phí của khu, kể cả phí đã ngừng dùng.</summary>
    Task<IReadOnlyList<ServiceFee>> ListServiceFeesAsync(long propertyId, CancellationToken cancellationToken);

    Task<MeterReading> GetMoveInReadingAsync(long leaseId, CancellationToken cancellationToken);

    /// <summary>Cọc đang giữ (17.5 quy tắc 19).</summary>
    Task<long> SumDepositHeldAsync(long leaseId, CancellationToken cancellationToken);

    void Add(Tenant tenant);

    void Add(TenantDocument document);

    void Add(Lease lease);

    void Add(LeaseOccupant occupant);

    void Add(LeaseServiceFee serviceFee);

    void Add(MeterReading reading);

    void Remove(TenantDocument document);

    void Remove(LeaseOccupant occupant);

    void Remove(LeaseServiceFee serviceFee);
}
