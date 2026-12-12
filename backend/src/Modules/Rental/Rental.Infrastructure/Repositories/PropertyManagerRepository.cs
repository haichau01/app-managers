using AppManagers.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Rental.Application.Abstractions;
using Rental.Domain.Access;

namespace Rental.Infrastructure.Repositories;

internal sealed class PropertyManagerRepository(AppDbContext dbContext) : IPropertyManagerRepository
{
    public Task<PropertyManager?> FindByUserAsync(long userId, CancellationToken cancellationToken) =>
        dbContext.Set<PropertyManager>().SingleOrDefaultAsync(manager => manager.UserId == userId, cancellationToken);

    public void Add(PropertyManager propertyManager) => dbContext.Add(propertyManager);

    public void Remove(PropertyManager propertyManager) => dbContext.Remove(propertyManager);
}
