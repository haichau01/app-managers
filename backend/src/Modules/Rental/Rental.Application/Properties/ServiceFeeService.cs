using AppManagers.Shared.Abstractions;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Common;
using Rental.Application.Records;
using Rental.Domain.Common;
using Rental.Domain.Properties;

namespace Rental.Application.Properties;

/// <summary>Phí dịch vụ của một khu (PF13, PM04).</summary>
public sealed class ServiceFeeService(
    IUnitOfWork unitOfWork,
    RentalAccess access,
    IPropertyRepository properties,
    IPropertyQueries queries,
    IRentalAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<ServiceFeeView>> ListAsync(long propertyId, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        return await queries.ListServiceFeesAsync(propertyId, cancellationToken);
    }

    /// <returns>Id của phí mới.</returns>
    public Task<long> CreateAsync(long propertyId, ServiceFeeInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var fee = ServiceFee.Create(propertyId, input.Name ?? "", input.ParseBasis(), input.UnitPrice, timeProvider.GetUtcNow());
                properties.Add(fee);

                // Lưu để có id ghi vào nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                var values = new { fee.Name, fee.Basis, fee.UnitPrice };
                auditLogger.Log(propertyId, RentalAudit.CreateServiceFee, RentalAudit.ServiceFeesTable, fee.Id, null, values);
                return fee.Id;
            },
            cancellationToken);

    public Task UpdateAsync(long propertyId, long serviceFeeId, ServiceFeeInput input, bool isActive, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var fee = await properties.FindServiceFeeAsync(propertyId, serviceFeeId, transactionToken) ?? throw RentalErrors.ServiceFeeNotFound();
                var before = ServiceFeeView.Of(fee);

                fee.Update(input.Name ?? "", input.ParseBasis(), input.UnitPrice, isActive, timeProvider.GetUtcNow());

                // Ghi cả phí, không chỉ trường đổi, để dòng nhật ký đọc được là phí nào
                var after = ServiceFeeView.Of(fee);
                if (before != after)
                {
                    auditLogger.Log(propertyId, RentalAudit.UpdateServiceFee, RentalAudit.ServiceFeesTable, serviceFeeId, before, after);
                }
            },
            cancellationToken);
}

/// <param name="Basis">PER_ROOM, PER_PERSON hoặc PER_VEHICLE.</param>
public sealed record ServiceFeeInput(string? Name, string? Basis, long? UnitPrice)
{
    internal ServiceFeeBasis ParseBasis() => EnumNames.Parse<ServiceFeeBasis>(Basis, "cách tính phí");
}

public sealed record ServiceFeeView(long Id, string Name, string Basis, long UnitPrice, bool IsActive)
{
    public static ServiceFeeView Of(ServiceFee fee) => new(fee.Id, fee.Name, EnumNames.Of(fee.Basis), fee.UnitPrice, fee.IsActive);
}
