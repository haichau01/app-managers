using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Cashbook;
using CarWash.Domain.Cashbook;

namespace CarWash.Infrastructure.Repositories.Cashbook;

internal sealed class FundRepository(AppDbContext dbContext) : IFundRepository
{
    public void Add(Fund fund) => dbContext.Set<Fund>().Add(fund);
}
