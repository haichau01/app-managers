using Rental.Application.Access;
using Rental.Application.Billing;
using Rental.Domain.Billing;

namespace Rental.Application.Abstractions;

/// <summary>Phần đọc của chốt chỉ số, hoá đơn; không kiểm tra quyền, use case kiểm tra trước bằng <see cref="RentalAccess"/>.</summary>
public interface IBillingQueries
{
    /// <summary>Phòng đang thuê có hợp đồng bắt đầu không sau <paramref name="lastReadOn"/>, xếp theo mã phòng.</summary>
    Task<IReadOnlyList<MeterSheetRow>> ListMeterSheetRowsAsync(
        long propertyId, BillingPeriod period, DateOnly lastReadOn, CancellationToken cancellationToken);

    /// <summary>Cả hoá đơn đã huỷ, xếp theo mã phòng.</summary>
    Task<IReadOnlyList<BillListItem>> ListBillsAsync(long propertyId, BillingPeriod period, CancellationToken cancellationToken);

    Task<BillDetail?> FindBillAsync(long propertyId, long billId, CancellationToken cancellationToken);
}
