using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Records;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Records;
using Rental.Domain.Common;

namespace Rental.Application.Properties;

/// <summary>Xem, sửa cài đặt của một khu (PF01, PF14, PM04). Mã ngắn không sửa được (D24).</summary>
public sealed class PropertySettingsService(
    IUnitOfWork unitOfWork,
    RentalAccess access,
    IPropertyQueries queries,
    IRentalAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public async Task<PropertyView> GetAsync(long propertyId, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        return await queries.FindAsync(propertyId, cancellationToken) ?? throw RentalErrors.PropertyNotFound();
    }

    public Task UpdateAsync(long propertyId, PropertySettingsInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var property = await access.LockForWriteAsync(propertyId, transactionToken);
                var before = PropertyView.Of(property);

                property.Update(input.ToSettings(), timeProvider.GetUtcNow());

                var after = PropertyView.Of(property);
                var changes = new AuditChanges()
                    .Compare("name", before.Name, after.Name)
                    .Compare("address", before.Address, after.Address)
                    .Compare("electricityPrice", before.ElectricityPrice, after.ElectricityPrice)
                    .Compare("waterPricing", before.WaterPricing, after.WaterPricing)
                    .Compare("waterPrice", before.WaterPrice, after.WaterPrice)
                    .Compare("billingDay", before.BillingDay, after.BillingDay);
                if (!changes.IsEmpty)
                {
                    auditLogger.Log(
                        propertyId, RentalAudit.UpdateProperty, RentalAudit.PropertiesTable, propertyId, changes.OldValues, changes.NewValues);
                }
            },
            cancellationToken);
}
