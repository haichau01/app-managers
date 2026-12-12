using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;
using Rental.Application.Abstractions;
using Rental.Application.Records;
using Rental.Domain.Properties;
using Rental.Domain.Records;

namespace Rental.Infrastructure.Queries;

internal sealed class RentalAuditLogQueries(AppDbContext dbContext) : IRentalAuditLogQueries
{
    public async Task<IReadOnlyList<RentalAuditLogEntry>> ListAsync(RentalAuditLogQuery query, CancellationToken cancellationToken)
    {
        var logs = dbContext.Set<RentalAuditLog>()
            .AsNoTracking()
            .Where(log => query.PropertyId == null || log.PropertyId == query.PropertyId)
            .Where(log => query.FromInclusive == null || log.CreatedAt >= query.FromInclusive)
            .Where(log => query.ToExclusive == null || log.CreatedAt < query.ToExclusive)
            .Where(log => query.UserId == null || log.UserId == query.UserId)
            .Where(log => query.BeforeId == null || log.Id < query.BeforeId)
            .OrderByDescending(log => log.Id)
            .Take(query.Take);

        var rows = await (
            from log in logs
            join user in dbContext.Set<User>() on log.UserId equals user.Id
            join property in dbContext.Set<Property>() on log.PropertyId equals property.Id
            orderby log.Id descending
            select new { Log = log, user.LastName, user.FirstName, PropertyName = property.Name })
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
