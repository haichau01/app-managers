using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Cashbook;
using CarWash.Domain.Cashbook;

namespace CarWash.Infrastructure.Repositories.Cashbook;

internal sealed class FundEntryRepository(AppDbContext dbContext) : IFundEntryRepository
{
    public void Add(FundEntry entry) => dbContext.Set<FundEntry>().Add(entry);
}
