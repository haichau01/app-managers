using Rental.Application.Records;

namespace Rental.Application.Abstractions;

public interface IRentalAuditLogQueries
{
    /// <summary>Mới nhất trước (id giảm dần), kèm họ tên người làm.</summary>
    Task<IReadOnlyList<RentalAuditLogEntry>> ListAsync(RentalAuditLogQuery query, CancellationToken cancellationToken);
}
