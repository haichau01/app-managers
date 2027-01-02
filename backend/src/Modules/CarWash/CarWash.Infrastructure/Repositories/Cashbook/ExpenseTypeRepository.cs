using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Trash;
using CarWash.Application.Cashbook;
using CarWash.Domain.Cashbook;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Repositories.Cashbook;

internal sealed class ExpenseTypeRepository(AppDbContext dbContext) : IExpenseTypeRepository
{
    public Task<ExpenseType?> FindForChangeAsync(long expenseTypeId, CancellationToken cancellationToken) =>
        dbContext.Set<ExpenseType>().NotInTrash().SingleOrDefaultAsync(type => type.Id == expenseTypeId, cancellationToken);

    public void Add(ExpenseType expenseType) => dbContext.Set<ExpenseType>().Add(expenseType);
}
