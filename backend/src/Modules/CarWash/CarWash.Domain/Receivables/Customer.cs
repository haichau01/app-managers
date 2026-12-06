using AppManagers.Shared.Common;
using CarWash.Domain.Common;

namespace CarWash.Domain.Receivables;

/// <summary>Khách hàng (mục 9.3, khach_hang). Sửa khách không đổi bản sao tên, số điện thoại, biển số trên đơn cũ (F40).</summary>
public sealed class Customer
{
    private Customer()
    {
    }

    public static Customer Create(CustomerContact contact, DateTimeOffset now) => new()
    {
        Name = contact.Name,
        UnaccentedName = DiacriticsRemover.ToUnaccentedLowercase(contact.Name),
        Phone = contact.Phone,
        LicensePlate = contact.LicensePlate,
        IsActive = true,
        BusinessLine = BusinessLine.CarWash,
        CreatedAt = now,
        UpdatedAt = now,
    };

    public long Id { get; private set; }

    public string Name { get; private set; } = null!;

    public string UnaccentedName { get; private set; } = null!;

    public string? Phone { get; private set; }

    public string? LicensePlate { get; private set; }

    public bool CanOweDebt { get; private set; }

    public bool IsActive { get; private set; }

    public BusinessLine BusinessLine { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>M21: khách đang được phép nợ hoặc còn nợ thì không xoá trống cả số điện thoại lẫn biển số.</summary>
    public void UpdateContact(CustomerContact contact, long remainingDebt, DateTimeOffset now)
    {
        if ((CanOweDebt || remainingDebt > 0) && !contact.IsIdentifiable)
        {
            throw CustomerErrors.DebtorNotIdentifiable();
        }

        Name = contact.Name;
        UnaccentedName = DiacriticsRemover.ToUnaccentedLowercase(contact.Name);
        Phone = contact.Phone;
        LicensePlate = contact.LicensePlate;
        UpdatedAt = now;
    }

    /// <summary>Muốn nợ phải có số điện thoại hoặc biển số (M21, 9.3).</summary>
    /// <returns>Có đổi hay không.</returns>
    public bool AllowDebt(DateTimeOffset now)
    {
        if (CanOweDebt)
        {
            return false;
        }

        if (Phone is null && LicensePlate is null)
        {
            throw CustomerErrors.DebtorNotIdentifiable();
        }

        CanOweDebt = true;
        UpdatedAt = now;
        return true;
    }

    /// <returns>Có đổi hay không.</returns>
    public bool DisallowDebt(DateTimeOffset now)
    {
        if (!CanOweDebt)
        {
            return false;
        }

        CanOweDebt = false;
        UpdatedAt = now;
        return true;
    }

    /// <summary>M21: chỉ ngừng dùng khi hết nợ.</summary>
    /// <returns>Có đổi hay không.</returns>
    public bool Deactivate(long remainingDebt, DateTimeOffset now)
    {
        if (!IsActive)
        {
            return false;
        }

        if (remainingDebt > 0)
        {
            throw CustomerErrors.HasDebt(remainingDebt);
        }

        IsActive = false;
        UpdatedAt = now;
        return true;
    }

    /// <returns>Có đổi hay không.</returns>
    public bool Activate(DateTimeOffset now)
    {
        if (IsActive)
        {
            return false;
        }

        IsActive = true;
        UpdatedAt = now;
        return true;
    }
}
