using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.Infrastructure.Persistence.Auth;

internal sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    public Task<bool> AnyAsync(CancellationToken cancellationToken) => dbContext.Set<User>().AnyAsync(cancellationToken);

    public void Add(User user) => dbContext.Set<User>().Add(user);
}
