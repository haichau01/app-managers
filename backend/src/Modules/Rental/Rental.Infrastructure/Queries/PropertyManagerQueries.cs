using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Auth.Domain;
using Microsoft.EntityFrameworkCore;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Administration;
using Rental.Domain.Access;
using Rental.Domain.Properties;

namespace Rental.Infrastructure.Queries;

internal sealed class PropertyManagerQueries(AppDbContext dbContext) : IPropertyManagerQueries
{
    // Khu trong Thùng rác thì người được giao như chưa có khu; khôi phục khu là vào lại được (PF25)
    private IQueryable<PropertyManager> Managers => dbContext.Set<PropertyManager>()
        .AsNoTracking()
        .Where(manager => dbContext.Set<Property>().Any(property => property.Id == manager.PropertyId && property.DeletedAt == null));

    public async Task<RentalUser?> FindRentalUserAsync(long userId, CancellationToken cancellationToken)
    {
        var row = await (
            from user in dbContext.Set<User>()
            where user.Id == userId
            join manager in Managers on user.Id equals manager.UserId into assignments
            from assignment in assignments.DefaultIfEmpty()
            select new { user.Role, PropertyId = assignment == null ? (long?)null : assignment.PropertyId })
            .SingleOrDefaultAsync(cancellationToken);

        return row switch
        {
            { Role: UserRole.SuperAdmin or UserRole.Administrator } => new RentalUser(userId, PropertyId: null),
            // Chủ tiệm được giao khu rồi bị hạ thành thu ngân vẫn còn dòng giao khu, nhưng thu ngân không vào phòng trọ
            { Role: UserRole.PropertyManager or UserRole.Owner, PropertyId: { } propertyId } => new RentalUser(userId, propertyId),
            _ => null,
        };
    }

    public async Task<IReadOnlyList<PropertyManagerSummary>> ListAsync(CancellationToken cancellationToken)
    {
        var rows = await (
            from user in dbContext.Set<User>()
            join manager in Managers on user.Id equals manager.UserId into assignments
            from assignment in assignments.DefaultIfEmpty()
            join property in dbContext.Set<Property>() on assignment.PropertyId equals property.Id into properties
            from property in properties.DefaultIfEmpty()
            // Khu bị xoá (PF25) thì quản lý khu không còn dòng giao khu, nhưng phải còn thấy để giao khu khác
            where user.DeletedAt == null && (assignment != null || user.Role == UserRole.PropertyManager)
            orderby assignment == null, assignment.Id, user.Id
            select new
            {
                user.Id,
                user.Username,
                user.LastName,
                user.FirstName,
                user.Role,
                user.Status,
                PropertyId = property == null ? (long?)null : property.Id,
                PropertyName = property == null ? null : property.Name,
            })
            .ToListAsync(cancellationToken);

        return
        [
            .. rows.Select(row => new PropertyManagerSummary(
                row.Id,
                row.Username,
                row.LastName,
                row.FirstName,
                User.ComposeFullName(row.LastName, row.FirstName),
                EnumDatabaseValues.From(row.Role),
                EnumDatabaseValues.From(row.Status),
                row.PropertyId,
                row.PropertyName)),
        ];
    }

    public async Task<IReadOnlyList<AssignableOwner>> ListAssignableOwnersAsync(CancellationToken cancellationToken)
    {
        var rows = await dbContext.Set<User>()
            .AsNoTracking()
            .Where(user => user.Role == UserRole.Owner && user.Status == UserStatus.Active && user.DeletedAt == null)
            .Where(user => !Managers.Any(manager => manager.UserId == user.Id))
            .OrderBy(user => user.Id)
            .Select(user => new { user.Id, user.Username, user.LastName, user.FirstName })
            .ToListAsync(cancellationToken);

        return [.. rows.Select(row => new AssignableOwner(row.Id, row.Username, User.ComposeFullName(row.LastName, row.FirstName)))];
    }
}
