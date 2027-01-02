using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Persistence.Records;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;
using Rental.Application.Abstractions;
using Rental.Application.Records;
using Rental.Domain.Properties;
using Rental.Domain.Records;

namespace Rental.Infrastructure.Queries;

internal sealed class RentalAuditLogQueries(AppDbContext dbContext) : IRentalAuditLogQueries
{
    private const string DeletedPropertyName = "Nhà trọ đã xoá";

    public async Task<IReadOnlyList<RentalAuditLogEntry>> ListAsync(RentalAuditLogQuery query, CancellationToken cancellationToken)
    {
        var logs = dbContext.Set<RentalAuditLog>()
            .AsNoTracking()
            .Where(log => query.PropertyId == null || log.PropertyId == query.PropertyId)
            .Where(log => query.FromInclusive == null || log.CreatedAt >= query.FromInclusive)
            .Where(log => query.ToExclusive == null || log.CreatedAt < query.ToExclusive)
            .Where(log => query.UserId == null || log.UserId == query.UserId)
            .Where(log => query.BeforeId == null || log.Id < query.BeforeId);
        if (query.Search is { } search)
        {
            logs = logs.Where(log =>
                search.Actions.Contains(log.Action)
                || AuditLogSearchSql.ShownValues(log.OldValues, log.NewValues).Contains(search.Text)
                || dbContext.Set<User>().Any(user =>
                    user.Id == log.UserId
                    && AuditLogSearchSql.Unaccented(user.LastName + " " + user.FirstName).Contains(search.Text)));
        }

        var rows = await (
            from log in logs.OrderByDescending(log => log.Id).Take(query.Take)
            join user in dbContext.Set<User>() on log.UserId equals user.Id
            // Khu đã xoá (PF25) thì không còn dòng, nhật ký vẫn phải hiện
            join property in dbContext.Set<Property>() on log.PropertyId equals property.Id into properties
            from property in properties.DefaultIfEmpty()
            orderby log.Id descending
            select new { Log = log, user.LastName, user.FirstName, PropertyName = property == null ? DeletedPropertyName : property.Name })
            .ToListAsync(cancellationToken);

        return
        [
            .. rows.Select(row => new RentalAuditLogEntry(
                row.Log.Id,
                row.Log.CreatedAt,
                row.PropertyName,
                User.ComposeFullName(row.LastName, row.FirstName),
                row.Log.Action,
                row.Log.EntityType,
                row.Log.EntityId,
                row.Log.OldValues,
                row.Log.NewValues)),
        ];
    }
}
