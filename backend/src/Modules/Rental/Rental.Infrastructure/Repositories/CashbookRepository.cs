using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using Microsoft.EntityFrameworkCore;
using Rental.Application.Abstractions;
using Rental.Domain.Cashbook;

namespace Rental.Infrastructure.Repositories;

internal sealed class CashbookRepository(AppDbContext dbContext) : ICashbookRepository
{
    public Task<Fund?> FindFundAsync(long propertyId, long fundId, CancellationToken cancellationToken) =>
        dbContext.Set<Fund>().NotInTrash().SingleOrDefaultAsync(fund => fund.Id == fundId && fund.PropertyId == propertyId, cancellationToken);

    public Task<long?> FindPropertyIdOfFundAsync(long fundId, CancellationToken cancellationToken) =>
        dbContext.Set<Fund>().Where(fund => fund.Id == fundId).Select(fund => (long?)fund.PropertyId).SingleOrDefaultAsync(cancellationToken);

    // Tính cả phiếu trong Thùng rác: khôi phục thì phiếu không được nằm trước ngày bắt đầu của quỹ (PF26)
    public Task<DateTimeOffset?> FindFirstEntryTimeAsync(long fundId, CancellationToken cancellationToken) =>
        dbContext.Set<FundEntry>()
            .IgnoreQueryFilters()
            .Where(entry => entry.FundId == fundId)
            .MinAsync(entry => (DateTimeOffset?)entry.OccurredAt, cancellationToken);

    public async Task<IReadOnlyList<FundEntry>> ListDocumentAsync(long propertyId, long fundEntryId, CancellationToken cancellationToken) =>
        await Document(propertyId, fundEntryId).OrderBy(entry => entry.Id).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<long>> ListPropertyIdsOfDocumentAsync(
        long propertyId, long fundEntryId, CancellationToken cancellationToken) =>
        await Document(propertyId, fundEntryId)
            .Join(dbContext.Set<Fund>(), entry => entry.FundId, fund => fund.Id, (_, fund) => fund.PropertyId)
            .Distinct()
            .ToListAsync(cancellationToken);

    public Task<FundEntry?> FindByIdempotencyKeyAsync(long propertyId, string idempotencyKey, CancellationToken cancellationToken) =>
        EntriesOf(propertyId).IgnoreQueryFilters().SingleOrDefaultAsync(entry => entry.IdempotencyKey == idempotencyKey, cancellationToken);

    public async Task<IReadOnlyList<FundEntry>> ListActiveEntriesOfLeaseAsync(
        long leaseId, FundEntryKind kind, CancellationToken cancellationToken) =>
        await dbContext.Set<FundEntry>()
            .Where(entry => entry.LeaseId == leaseId && entry.Kind == kind && entry.Status == FundEntryStatus.Active)
            .OrderBy(entry => entry.Id)
            .ToListAsync(cancellationToken);

    public void Add(Fund fund) => dbContext.Add(fund);

    public void Add(FundEntry entry) => dbContext.Add(entry);

    // Phiếu phải thuộc khu này; đầu kia của lần chuyển quỹ có thể ở khu khác
    private IQueryable<FundEntry> Document(long propertyId, long fundEntryId) =>
        dbContext.Set<FundEntry>().Where(entry =>
            EntriesOf(propertyId).Any(own => own.Id == fundEntryId && (entry.Id == own.Id || entry.Id == own.CounterpartEntryId)));

    private IQueryable<FundEntry> EntriesOf(long propertyId) =>
        dbContext.Set<FundEntry>().Where(entry =>
            dbContext.Set<Fund>().Any(fund => fund.Id == entry.FundId && fund.PropertyId == propertyId));
}
