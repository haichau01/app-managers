using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;
using Rental.Application.Abstractions;
using Rental.Application.Cashbook;
using Rental.Application.Common;
using Rental.Domain.Cashbook;
using Rental.Domain.Properties;

namespace Rental.Infrastructure.Queries;

internal sealed class CashbookQueries(AppDbContext dbContext) : ICashbookQueries
{
    public async Task<IReadOnlyList<FundView>> ListFundsAsync(long propertyId, CancellationToken cancellationToken)
    {
        var rows = await dbContext.Set<Fund>()
            .AsNoTracking()
            .Where(fund => fund.PropertyId == propertyId)
            .OrderBy(fund => fund.Kind == FundKind.Cash ? 0 : 1)
            .ThenByDescending(fund => fund.IsActive)
            .ThenBy(fund => fund.Id)
            .Select(fund => new
            {
                Fund = fund,
                IsDeleted = EF.Property<long?>(fund, TrashModel.TrashEntryId) != null,
                Movement = dbContext.Set<FundEntry>()
                    .Where(entry => entry.FundId == fund.Id && entry.Status == FundEntryStatus.Active)
                    .Sum(entry => entry.Direction == FundDirection.In ? entry.Amount : -entry.Amount),
            })
            .ToListAsync(cancellationToken);

        return
        [
            .. rows.Where(row => !row.IsDeleted || row.Fund.OpeningBalance + row.Movement != 0).Select(row => new FundView(
                row.Fund.Id,
                row.Fund.Name,
                EnumNames.Of(row.Fund.Kind),
                row.Fund.BankName,
                row.Fund.AccountNumber,
                row.Fund.IsActive && !row.IsDeleted,
                row.Fund.OpeningBalance,
                row.Fund.StartDate,
                row.Fund.OpeningBalance + row.Movement,
                row.IsDeleted)),
        ];
    }

    public async Task<FundEntryPage> ListEntriesAsync(FundEntryQuery query, CancellationToken cancellationToken)
    {
        FundEntryKind? kind = query.Kind is null ? null : EnumNames.Parse<FundEntryKind>(query.Kind, "loại phiếu");
        var entries =
            from entry in dbContext.Set<FundEntry>().AsNoTracking()
            join fund in dbContext.Set<Fund>() on entry.FundId equals fund.Id
            where fund.PropertyId == query.PropertyId
                && (query.FundId == null || fund.Id == query.FundId)
                && (kind == null || entry.Kind == kind)
                && (query.FromInclusive == null || entry.OccurredAt >= query.FromInclusive)
                && (query.ToExclusive == null || entry.OccurredAt < query.ToExclusive)
            select new { Entry = entry, FundName = fund.Name };

        var totalCount = await entries.CountAsync(cancellationToken);
        var rows = await entries
            .OrderByDescending(row => row.Entry.OccurredAt)
            .ThenByDescending(row => row.Entry.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new FundEntryPage(
            [
                .. rows.Select(row => new FundEntryListItem(
                    row.Entry.Id,
                    row.Entry.Code,
                    EnumNames.Of(row.Entry.Kind),
                    EnumNames.Of(row.Entry.Direction),
                    row.FundName,
                    row.Entry.Amount,
                    row.Entry.OccurredAt,
                    row.Entry.Description,
                    EnumNames.Of(row.Entry.Status))),
            ],
            totalCount,
            query.Page,
            query.PageSize);
    }

    public async Task<FundEntryDetail?> FindEntryAsync(long propertyId, long fundEntryId, CancellationToken cancellationToken)
    {
        var row = await (
            from entry in dbContext.Set<FundEntry>().AsNoTracking()
            join fund in dbContext.Set<Fund>() on entry.FundId equals fund.Id
            join creator in dbContext.Set<User>() on entry.CreatedById equals creator.Id
            where entry.Id == fundEntryId && fund.PropertyId == propertyId
            select new
            {
                Entry = entry,
                FundName = fund.Name,
                CreatorLastName = creator.LastName,
                CreatorFirstName = creator.FirstName,
                Canceller = dbContext.Set<User>()
                    .Where(user => user.Id == entry.CancelledById)
                    .Select(user => new { user.LastName, user.FirstName })
                    .FirstOrDefault(),
                Counterpart = (
                    from other in dbContext.Set<FundEntry>()
                    join otherFund in dbContext.Set<Fund>() on other.FundId equals otherFund.Id
                    join otherProperty in dbContext.Set<Property>() on otherFund.PropertyId equals otherProperty.Id
                    where other.Id == entry.CounterpartEntryId
                    select new { other.Code, FundName = otherFund.Name, PropertyId = otherProperty.Id, PropertyName = otherProperty.Name })
                    .FirstOrDefault(),
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            return null;
        }

        var found = row.Entry;
        return new FundEntryDetail(
            found.Id,
            found.Code,
            EnumNames.Of(found.Kind),
            EnumNames.Of(found.Direction),
            row.FundName,
            IsBetweenProperties: row.Counterpart is not null && row.Counterpart.PropertyId != propertyId,
            row.Counterpart?.FundName,
            row.Counterpart?.PropertyName,
            row.Counterpart?.Code,
            found.Amount,
            found.OccurredAt,
            found.Description,
            User.ComposeFullName(row.CreatorLastName, row.CreatorFirstName),
            found.CreatedAt,
            EnumNames.Of(found.Status),
            found.CancelReason,
            row.Canceller is null ? null : User.ComposeFullName(row.Canceller.LastName, row.Canceller.FirstName),
            found.CancelledAt);
    }
}
