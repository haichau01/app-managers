namespace Rental.Domain.Properties;

/// <summary>Khu trọ (mục 17.9, khu_tro). Giá ở đây là giá hiện tại; hoá đơn giữ bản chụp lúc tạo (17.5, quy tắc 3).</summary>
public sealed class Property
{
    /// <summary>Thời gian nằm trong Thùng rác trước khi tự xoá hẳn (PF25).</summary>
    public static readonly TimeSpan TrashRetention = TimeSpan.FromDays(30);

    private Property()
    {
    }

    public static Property Create(string code, PropertySettings settings, DateTimeOffset now)
    {
        var property = new Property { Code = PropertyCode.Require(code), CreatedAt = now };
        property.Update(settings, now);
        return property;
    }

    public long Id { get; private set; }

    /// <summary>Không có hàm nào đổi mã sau khi tạo.</summary>
    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public string? Address { get; private set; }

    /// <summary>Đồng mỗi kWh.</summary>
    public long ElectricityPrice { get; private set; }

    public WaterPricing WaterPricing { get; private set; }

    /// <summary>Đồng mỗi m³, mỗi người hoặc mỗi phòng, theo <see cref="WaterPricing"/>.</summary>
    public long WaterPrice { get; private set; }

    /// <summary>Ngày làm hoá đơn trong tháng; null là ngày cuối tháng (mặc định, mục 17.3).</summary>
    public int? BillingDay { get; private set; }

    /// <summary>Lúc bật bảo trì; null là không bảo trì (mục 17.2).</summary>
    public DateTimeOffset? UnderMaintenanceSince { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Lúc chuyển vào Thùng rác; null là đang dùng (PF25). Khu trong Thùng rác như không có ở mọi trang khác.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    public long? DeletedById { get; private set; }

    public bool IsUnderMaintenance => UnderMaintenanceSince is not null;

    public void Update(PropertySettings settings, DateTimeOffset now)
    {
        Name = settings.Name;
        Address = settings.Address;
        ElectricityPrice = settings.ElectricityPrice;
        WaterPricing = settings.WaterPricing;
        WaterPrice = settings.WaterPrice;
        BillingDay = settings.BillingDay;
        UpdatedAt = now;
    }

    public void MoveToTrash(long deletedById, DateTimeOffset now)
    {
        DeletedAt = now;
        DeletedById = deletedById;
        UpdatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        DeletedAt = null;
        DeletedById = null;
        UpdatedAt = now;
    }

    public void StartMaintenance(DateTimeOffset now)
    {
        UnderMaintenanceSince = now;
        UpdatedAt = now;
    }

    public void EndMaintenance(DateTimeOffset now)
    {
        UnderMaintenanceSince = null;
        UpdatedAt = now;
    }
}
