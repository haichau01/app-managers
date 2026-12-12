using AppManagers.Shared.Common;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Common;
using Rental.Domain.Billing;
using Rental.Domain.Common;
using Rental.Domain.Properties;

namespace Rental.Application.Reports;

/// <summary>Báo cáo tháng của khu, tổng các khu và tổng quan khu (PF07, PF17–PF19; PM01, PM13).</summary>
public sealed class RentalReportService(
    RentalAccess access,
    IRentalReportQueries reports,
    IPropertyQueries properties,
    IBillingQueries billing,
    ICashbookQueries cashbook,
    TimeProvider timeProvider)
{
    private const int ExpiringWithinDays = 30;

    private static readonly string Vacant = EnumNames.Of(RoomStatus.Vacant);
    private static readonly string Occupied = EnumNames.Of(RoomStatus.Occupied);
    private static readonly string UnderRepair = EnumNames.Of(RoomStatus.UnderRepair);

    public async Task<PropertyReport> GetAsync(long propertyId, string? periodText, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        return await FindReportAsync(propertyId, BillingPeriod.Parse(periodText, Today()), cancellationToken);
    }

    /// <summary>Chỉ cấp cao nhất; nhóm API quản trị đã chặn người khác (mục 17.2).</summary>
    public async Task<AllPropertiesReport> GetAllAsync(string? periodText, CancellationToken cancellationToken)
    {
        var period = BillingPeriod.Parse(periodText, Today());
        return new AllPropertiesReport(period.ToString(), await reports.ListReportsAsync(propertyId: null, period, cancellationToken));
    }

    public async Task<PropertyOverview> GetOverviewAsync(long propertyId, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        var today = Today();
        var period = BillingPeriod.Of(today);
        var property = await properties.FindAsync(propertyId, cancellationToken) ?? throw RentalErrors.PropertyNotFound();
        var rooms = await properties.ListRoomsAsync(propertyId, cancellationToken);
        var readings = await billing.ListMeterSheetRowsAsync(propertyId, period, today, cancellationToken);
        var funds = await cashbook.ListFundsAsync(propertyId, cancellationToken);
        return new PropertyOverview(
            period.ToString(),
            await FindReportAsync(propertyId, period, cancellationToken),
            rooms.Count(room => room.Status == Occupied),
            rooms.Count(room => room.Status != UnderRepair),
            funds.Sum(fund => fund.Balance),
            readings.Count(reading => reading.Current is null),
            property.BillingDay,
            await reports.ListIndebtedRoomsAsync(propertyId, cancellationToken),
            [
                .. rooms
                    .Where(room => room.Lease?.EndDate <= today.AddDays(ExpiringWithinDays))
                    .Select(room => new ExpiringLease(room.Id, room.Code, room.Lease!.EndDate!.Value))
                    .OrderBy(lease => lease.EndDate),
            ],
            [.. rooms.Where(room => room.Status == Vacant).Select(room => new VacantRoom(room.Id, room.Code))]);
    }

    private async Task<PropertyReport> FindReportAsync(long propertyId, BillingPeriod period, CancellationToken cancellationToken) =>
        (await reports.ListReportsAsync(propertyId, period, cancellationToken)).Single();

    private DateOnly Today() => VietnamClock.DateOf(timeProvider.GetUtcNow());
}
