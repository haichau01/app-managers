using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Auth.Domain;
using CarWash.Application.Sales;
using CarWash.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Queries;

internal sealed class PendingOrderQueries(AppDbContext dbContext) : IPendingOrderQueries
{
    public Task<SessionDevice?> FindSessionDeviceAsync(long sessionId, CancellationToken cancellationToken) =>
        dbContext.Set<UserSession>()
            .Where(session => session.Id == sessionId)
            .Join(dbContext.Set<Device>(), session => session.DeviceId, device => device.Id, (session, device) => new SessionDevice(device.Id, device.Code))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<PendingOrderSummary>> ListWaitingAsync(CancellationToken cancellationToken)
    {
        var rows = await dbContext.Set<PendingOrder>()
            .AsNoTracking()
            .Where(pending => pending.Status == PendingOrderStatus.Waiting)
            .OrderBy(pending => pending.CreatedAt)
            .ThenBy(pending => pending.Id)
            .ToListAsync(cancellationToken);
        return await SummariesAsync(rows, cancellationToken);
    }

    public Task<int> CountWaitingAsync(CancellationToken cancellationToken) =>
        dbContext.Set<PendingOrder>().CountAsync(pending => pending.Status == PendingOrderStatus.Waiting, cancellationToken);

    public async Task<PendingOrderSummary?> FindAsync(long pendingOrderId, CancellationToken cancellationToken)
    {
        var row = await dbContext.Set<PendingOrder>().AsNoTracking().SingleOrDefaultAsync(pending => pending.Id == pendingOrderId, cancellationToken);
        return row is null ? null : (await SummariesAsync([row], cancellationToken))[0];
    }

    private async Task<List<PendingOrderSummary>> SummariesAsync(List<PendingOrder> rows, CancellationToken cancellationToken)
    {
        var userNames = await UserNames.LoadAsync(dbContext, rows.SelectMany(row => new long?[] { row.SellerId, row.SenderId }), cancellationToken);
        var deviceIds = rows.Select(row => row.DeviceId).Distinct().ToList();
        var deviceCodes = await dbContext.Set<Device>()
            .AsNoTracking()
            .Where(device => deviceIds.Contains(device.Id))
            .ToDictionaryAsync(device => device.Id, device => device.Code, cancellationToken);
        return [.. rows.Select(row => new PendingOrderSummary(
            row.Id,
            row.TemporaryCode,
            PendingOrderStatuses.From(row.Status),
            row.BlockReason,
            row.AmountKept,
            row.ServerAmountDue,
            userNames[row.SellerId],
            userNames[row.SenderId],
            deviceCodes[row.DeviceId],
            row.CreatedAt,
            row.OrderId,
            row.Note,
            row.Payload))];
    }
}
