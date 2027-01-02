using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using CarWash.Application.Cashbook;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Repositories.Cashbook;

internal sealed class FundRepository(AppDbContext dbContext) : IFundRepository
{
    public async Task<IReadOnlyList<Fund>> ListForChangeAsync(BusinessLine businessLine, CancellationToken cancellationToken) =>
        await dbContext.Set<Fund>().NotInTrash().Where(fund => fund.BusinessLine == businessLine).ToListAsync(cancellationToken);

    public void Add(Fund fund) => dbContext.Set<Fund>().Add(fund);
}
