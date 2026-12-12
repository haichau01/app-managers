using Rental.Domain.Access;

namespace Rental.Application.Abstractions;

/// <summary>Dòng giao khu; mỗi người dùng tối đa một dòng.</summary>
public interface IPropertyManagerRepository
{
    Task<PropertyManager?> FindByUserAsync(long userId, CancellationToken cancellationToken);

    void Add(PropertyManager propertyManager);

    void Remove(PropertyManager propertyManager);
}
