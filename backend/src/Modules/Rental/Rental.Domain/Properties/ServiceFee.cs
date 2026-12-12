using AppManagers.Shared.Common;
using Rental.Domain.Common;

namespace Rental.Domain.Properties;

/// <summary>Phí dịch vụ của khu (mục 17.9, phi_dich_vu): wifi, rác, giữ xe. Không xoá, chỉ ngừng dùng.</summary>
public sealed class ServiceFee
{
    public const int MaxNameLength = 50;
    public const string InvalidUnitPriceCode = "INVALID_UNIT_PRICE";

    private ServiceFee()
    {
    }

    public static ServiceFee Create(long propertyId, string name, ServiceFeeBasis basis, long? unitPrice, DateTimeOffset now)
    {
        var fee = new ServiceFee { PropertyId = propertyId, CreatedAt = now };
        fee.Update(name, basis, unitPrice, isActive: true, now);
        return fee;
    }

    public long Id { get; private set; }

    public long PropertyId { get; private set; }

    public string Name { get; private set; } = null!;

    public ServiceFeeBasis Basis { get; private set; }

    public long UnitPrice { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public void Update(string name, ServiceFeeBasis basis, long? unitPrice, bool isActive, DateTimeOffset now)
    {
        var checkedName = NameRules.RequireName(name, MaxNameLength, "Tên phí");
        UnitPrice = PriceRules.RequirePrice(unitPrice, InvalidUnitPriceCode, "Đơn giá");
        Name = checkedName;
        Basis = basis;
        IsActive = isActive;
        UpdatedAt = now;
    }
}
