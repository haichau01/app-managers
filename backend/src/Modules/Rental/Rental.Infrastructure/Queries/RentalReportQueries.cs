using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Common;
using Microsoft.EntityFrameworkCore;
using Rental.Application.Abstractions;
using Rental.Application.Reports;
using Rental.Domain.Billing;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace Rental.Infrastructure.Queries;

internal sealed class RentalReportQueries(AppDbContext dbContext) : IRentalReportQueries
{
    public async Task<IReadOnlyList<PropertyReport>> ListReportsAsync(
        long? propertyId, BillingPeriod period, CancellationToken cancellationToken)
    {
        var properties = await dbContext.Set<Property>()
            .Where(property => propertyId == null || property.Id == propertyId)
            .OrderBy(property => property.Id)
            .Select(property => new { property.Id, property.Code, property.Name, IsDeleted = property.DeletedAt != null })
            .ToListAsync(cancellationToken);
        var revenues = await ListRevenuesAsync(propertyId, period, cancellationToken);
        var bills = await ListBillTotalsAsync(propertyId, period, cancellationToken);
        var entries = await SumFundEntriesAsync(propertyId, period, cancellationToken);
        var deductions = await SumDepositDeductionsAsync(propertyId, period, cancellationToken);
        var deposits = await SumDepositsHeldAsync(propertyId, cancellationToken);

        var reports = properties.Select(property =>
        {
            var (billCount, debtAmount) = bills.GetValueOrDefault(property.Id);
            return new PropertyReport(
                property.Id,
                property.Code,
                property.IsDeleted ? property.Name + DeletedProperties.NameSuffix : property.Name,
                property.IsDeleted,
                revenues.GetValueOrDefault(property.Id) ?? new RevenueBreakdown(0, 0, 0, 0, 0),
                billCount,
                entries.GetValueOrDefault((property.Id, FundEntryKind.RentIn))
                    - entries.GetValueOrDefault((property.Id, FundEntryKind.RentOut))
                    + deductions.GetValueOrDefault(property.Id),
                debtAmount,
                entries.GetValueOrDefault((property.Id, FundEntryKind.Expense)),
                deposits.GetValueOrDefault(property.Id));
        });

        // Khu đã xoá chỉ hiện ở tháng có số, để tổng các tháng cũ không đổi (PF25)
        return [.. reports.Where(report => !report.IsDeleted || HasAmounts(report))];
    }

    private static bool HasAmounts(PropertyReport report) => report.BillCount > 0 || report.ReceivedAmount != 0 || report.ExpenseAmount != 0;

    public async Task<IReadOnlyList<IndebtedRoom>> ListIndebtedRoomsAsync(long propertyId, CancellationToken cancellationToken)
    {
        var rows = await (
            from balance in BillBalances.Of(dbContext)
            join lease in dbContext.Set<Lease>() on balance.LeaseId equals lease.Id
            join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
            where room.PropertyId == propertyId && lease.Status == LeaseStatus.Active && balance.DebtAmount > 0
            select new { RoomId = room.Id, room.Code, balance.DebtAmount })
            .ToListAsync(cancellationToken);
        return
        [
            .. rows
                .GroupBy(row => (row.RoomId, row.Code))
                .Select(group => new IndebtedRoom(group.Key.RoomId, group.Key.Code, group.Sum(row => row.DebtAmount)))
                .OrderBy(room => room.RoomCode.Length)
                .ThenBy(room => room.RoomCode, StringComparer.Ordinal),
        ];
    }

    // 17.5 quy tắc 24: theo kỳ của hoá đơn, không tính hoá đơn huỷ
    private async Task<Dictionary<long, RevenueBreakdown>> ListRevenuesAsync(
        long? propertyId, BillingPeriod period, CancellationToken cancellationToken)
    {
        var rows = await (
            from line in dbContext.Set<BillLine>()
            join bill in dbContext.Set<Bill>() on line.BillId equals bill.Id
            join lease in dbContext.Set<Lease>() on bill.LeaseId equals lease.Id
            join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
            where bill.Period == period.FirstDay
                && bill.Status == BillStatus.Active
                && (propertyId == null || room.PropertyId == propertyId)
            group line.LineAmount by new { room.PropertyId, line.Kind } into lines
            select new { lines.Key.PropertyId, lines.Key.Kind, Amount = lines.Sum() })
            .ToListAsync(cancellationToken);
        return rows.GroupBy(row => row.PropertyId).ToDictionary(
            group => group.Key,
            group =>
            {
                var amounts = group.ToDictionary(row => row.Kind, row => row.Amount);
                return new RevenueBreakdown(
                    amounts.GetValueOrDefault(BillLineKind.Rent),
                    amounts.GetValueOrDefault(BillLineKind.Electricity),
                    amounts.GetValueOrDefault(BillLineKind.Water),
                    amounts.GetValueOrDefault(BillLineKind.Service),
                    amounts.GetValueOrDefault(BillLineKind.Addition) - amounts.GetValueOrDefault(BillLineKind.Deduction));
            });
    }

    private async Task<Dictionary<long, (int Count, long DebtAmount)>> ListBillTotalsAsync(
        long? propertyId, BillingPeriod period, CancellationToken cancellationToken)
    {
        var rows = await (
            from bill in dbContext.Set<Bill>()
            join balance in BillBalances.Of(dbContext) on bill.Id equals balance.BillId
            join lease in dbContext.Set<Lease>() on bill.LeaseId equals lease.Id
            join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
            where bill.Period == period.FirstDay
                && bill.Status == BillStatus.Active
                && (propertyId == null || room.PropertyId == propertyId)
            select new { room.PropertyId, balance.DebtAmount })
            .ToListAsync(cancellationToken);
        return rows.GroupBy(row => row.PropertyId).ToDictionary(group => group.Key, group => (group.Count(), group.Sum(row => row.DebtAmount)));
    }

    // 17.5 quy tắc 25, 26: theo ngày của phiếu, không tính phiếu huỷ
    private async Task<Dictionary<(long PropertyId, FundEntryKind Kind), long>> SumFundEntriesAsync(
        long? propertyId, BillingPeriod period, CancellationToken cancellationToken)
    {
        var (start, end) = InstantsOf(period);
        var rows = await (
            from entry in dbContext.Set<FundEntry>()
            join fund in dbContext.Set<Fund>() on entry.FundId equals fund.Id
            where entry.Status == FundEntryStatus.Active
                && (entry.Kind == FundEntryKind.RentIn || entry.Kind == FundEntryKind.RentOut || entry.Kind == FundEntryKind.Expense)
                && entry.OccurredAt >= start
                && entry.OccurredAt < end
                && (propertyId == null || fund.PropertyId == propertyId)
            group entry.Amount by new { fund.PropertyId, entry.Kind } into amounts
            select new { amounts.Key.PropertyId, amounts.Key.Kind, Amount = amounts.Sum() })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(row => (row.PropertyId, row.Kind), row => row.Amount);
    }

    private async Task<Dictionary<long, long>> SumDepositDeductionsAsync(
        long? propertyId, BillingPeriod period, CancellationToken cancellationToken)
    {
        var (start, end) = InstantsOf(period);
        return await (
            from deduction in dbContext.Set<DepositDeduction>()
            join lease in dbContext.Set<Lease>() on deduction.LeaseId equals lease.Id
            join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
            where deduction.Status == FundEntryStatus.Active
                && deduction.CreatedAt >= start
                && deduction.CreatedAt < end
                && (propertyId == null || room.PropertyId == propertyId)
            group deduction.Amount by room.PropertyId into amounts
            select new { PropertyId = amounts.Key, Amount = amounts.Sum() })
            .ToDictionaryAsync(row => row.PropertyId, row => row.Amount, cancellationToken);
    }

    private async Task<Dictionary<long, long>> SumDepositsHeldAsync(long? propertyId, CancellationToken cancellationToken)
    {
        var rows = await (
            from deposit in DepositBalances.Of(dbContext)
            join lease in dbContext.Set<Lease>() on deposit.LeaseId equals lease.Id
            join room in dbContext.Set<Room>() on lease.RoomId equals room.Id
            where propertyId == null || room.PropertyId == propertyId
            select new { room.PropertyId, deposit.Held })
            .ToListAsync(cancellationToken);
        return rows.GroupBy(row => row.PropertyId).ToDictionary(group => group.Key, group => group.Sum(row => row.Held));
    }

    private static (DateTimeOffset Start, DateTimeOffset End) InstantsOf(BillingPeriod period) =>
        (VietnamClock.StartOf(period.FirstDay), VietnamClock.StartOf(period.LastDay.AddDays(1)));
}
