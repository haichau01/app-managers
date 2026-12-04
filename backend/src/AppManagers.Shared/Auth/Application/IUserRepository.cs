using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

public interface IUserRepository
{
    Task<bool> AnyAsync(CancellationToken cancellationToken);

    void Add(User user);
}
