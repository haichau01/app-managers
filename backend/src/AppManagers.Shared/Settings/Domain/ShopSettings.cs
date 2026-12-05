using System.Text.RegularExpressions;
using AppManagers.Shared.Common;

namespace AppManagers.Shared.Settings.Domain;

/// <summary>Thông tin tiệm, mục 9.3 bảng cai_dat_tiem. Chỉ có một dòng.</summary>
public sealed partial class ShopSettings
{
    // Mục 9.3: ten_tiem chuỗi 100, dia_chi chuỗi 200, so_dien_thoai chuỗi 20
    public const int MaxNameLength = 100;
    public const int MaxAddressLength = 200;
    public const int MaxPhoneLength = 20;

    public const string InvalidAddressCode = "INVALID_ADDRESS";
    public const string InvalidPhoneCode = "INVALID_PHONE";

    private ShopSettings()
    {
    }

    /// <summary>Thông tin tiệm tạo bằng lệnh init; địa chỉ, số điện thoại chủ tiệm thêm sau ở M20.</summary>
    public static ShopSettings Create(string name, DateTimeOffset now) => new()
    {
        Name = RequireShopName(name),
        CreatedAt = now,
        UpdatedAt = now,
    };

    /// <summary>Chủ tiệm sửa ở M20. Địa chỉ, số điện thoại trống thì lưu NULL.</summary>
    public void Update(string name, string? address, string? phone, DateTimeOffset now)
    {
        // Kiểm tra hết rồi mới gán, để dữ liệu sai không đổi được một nửa
        var checkedName = RequireShopName(name);
        var checkedAddress = OptionalAddress(address);
        var checkedPhone = OptionalPhone(phone);

        Name = checkedName;
        Address = checkedAddress;
        Phone = checkedPhone;
        UpdatedAt = now;
    }

    private static string RequireShopName(string name) => NameRules.RequireName(name, MaxNameLength, "Tên tiệm");

    private static string? OptionalAddress(string? address)
    {
        var normalized = NameRules.Normalize(address);
        if (normalized.Length > MaxAddressLength)
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                InvalidAddressCode,
                $"Địa chỉ tối đa {MaxAddressLength} ký tự.");
        }

        return normalized.Length == 0 ? null : normalized;
    }

    private static string? OptionalPhone(string? phone)
    {
        var trimmed = phone?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return null;
        }

        if (trimmed.Length > MaxPhoneLength || !AllowedPhone().IsMatch(trimmed))
        {
            throw new BusinessRuleException(
                BusinessRuleKind.Invalid,
                InvalidPhoneCode,
                $"Số điện thoại tối đa {MaxPhoneLength} ký tự, chỉ gồm số, dấu cách và + . -");
        }

        return trimmed;
    }

    // Cho phép cách viết quen thuộc như "0901 234 567", "+84 901.234.567"; không kiểm tra nhà mạng
    [GeneratedRegex(@"^[0-9 +.\-]+$")]
    private static partial Regex AllowedPhone();

    public long Id { get; private set; }

    public string Name { get; private set; } = null!;

    public string? Address { get; private set; }

    public string? Phone { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
