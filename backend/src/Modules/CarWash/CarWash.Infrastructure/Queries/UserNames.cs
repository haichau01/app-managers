using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure.Queries;

/// <summary>Mục 3.2: mọi chỗ ghi người dùng họ tên đầy đủ.</summary>
internal static class UserNames
{
    /// <summary>Họ tên theo id; id trống bị bỏ qua.</summary>
    public static async Task<Dictionary<long, string>> LoadAsync(AppDbContext dbContext, IEnumerable<long?> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.OfType<long>().Distinct().ToList();
        var users = await dbContext.Set<User>()
            .AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .Select(user => new { user.Id, user.LastName, user.FirstName })
            .ToListAsync(cancellationToken);
        return users.ToDictionary(user => user.Id, user => User.ComposeFullName(user.LastName, user.FirstName));
    }
}
