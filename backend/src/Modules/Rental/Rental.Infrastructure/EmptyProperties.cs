using AppManagers.Infrastructure.Persistence;
using Rental.Domain.Access;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace Rental.Infrastructure;

/// <summary>
/// Khu chưa có gì nên xoá hẳn được (PF25): không tính quỹ tự tạo còn 0đ và phí dịch vụ, hai thứ này xoá theo khu. Hoá đơn, hợp đồng luôn
/// có phòng nên không cần hỏi riêng. Một chỗ quyết định cho nút xoá ở PM16 và lúc xoá.
/// </summary>
internal static class EmptyProperties
{
    public static IQueryable<Property> Of(AppDbContext dbContext) =>
        dbContext.Set<Property>().Where(property =>
            !dbContext.Set<Room>().Any(room => room.PropertyId == property.Id)
            && !dbContext.Set<Tenant>().Any(tenant => tenant.PropertyId == property.Id)
            && !dbContext.Set<PropertyManager>().Any(manager => manager.PropertyId == property.Id)
            && !dbContext.Set<Fund>().Any(fund => fund.PropertyId == property.Id
                && (fund.OpeningBalance != 0 || dbContext.Set<FundEntry>().Any(entry => entry.FundId == fund.Id))));
}
