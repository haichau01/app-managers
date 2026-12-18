using AppManagers.Shared.Common;

namespace Rental.Domain.Leasing;

/// <summary>
/// Khách thuê của một khu (PF08, mục 17.9, khach_thue). Ảnh CCCD ở <see cref="TenantDocument"/>, cố ý không có thuộc tính trỏ
/// tới ảnh: danh sách khách không nạp nhầm ảnh được (L9).
/// </summary>
public sealed class Tenant
{
    public const int MaxNameLength = 100;
    public const int MaxPhoneLength = 11;
    public const int MaxIdNumberLength = 12;

    private const int MinPhoneLength = 9;
    private const int OldIdNumberLength = 9;

    private static readonly DateOnly EarliestBirthDate = new(1900, 1, 1);

    private Tenant()
    {
    }

    public static Tenant Create(
        long propertyId, string fullName, string? phone, DateOnly? birthDate, string? idNumber, string idempotencyKey, DateTimeOffset now)
    {
        var tenant = new Tenant { PropertyId = propertyId, IdempotencyKey = idempotencyKey, CreatedAt = now };
        tenant.Update(fullName, phone, birthDate, idNumber, now);
        return tenant;
    }

    public long Id { get; private set; }

    public long PropertyId { get; private set; }

    public string FullName { get; private set; } = null!;

    /// <summary>Chỉ chữ số.</summary>
    public string? Phone { get; private set; }

    public DateOnly? BirthDate { get; private set; }

    /// <summary>Số CCCD: dữ liệu nhạy cảm, không ghi vào log hay nhật ký (mục 17.8).</summary>
    public string? IdNumber { get; private set; }

    /// <summary>Null ở khách thêm trước khi có mã chống trùng.</summary>
    public string? IdempotencyKey { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public void Update(string fullName, string? phone, DateOnly? birthDate, string? idNumber, DateTimeOffset now)
    {
        var checkedName = NameRules.RequireName(fullName, MaxNameLength, "Họ tên khách");
        var phoneDigits = OptionalDigits(phone, LeasingErrors.InvalidPhone);
        if (phoneDigits is not null && phoneDigits.Length is < MinPhoneLength or > MaxPhoneLength)
        {
            throw LeasingErrors.InvalidPhone();
        }

        var idNumberDigits = OptionalDigits(idNumber, LeasingErrors.InvalidIdNumber);
        if (idNumberDigits is not null && idNumberDigits.Length is not (OldIdNumberLength or MaxIdNumberLength))
        {
            throw LeasingErrors.InvalidIdNumber();
        }

        if (birthDate < EarliestBirthDate || birthDate > VietnamClock.DateOf(now))
        {
            throw LeasingErrors.InvalidBirthDate();
        }

        FullName = checkedName;
        Phone = phoneDigits;
        BirthDate = birthDate;
        IdNumber = idNumberDigits;
        UpdatedAt = now;
    }

    // Người dùng hay gõ "0909 123 412", "079 096 001 234": bỏ dấu ngăn rồi mới kiểm tra
    private static string? OptionalDigits(string? text, Func<BusinessRuleException> toError)
    {
        var digits = string.Concat(NameRules.Normalize(text).Where(character => character is not (' ' or '.' or '-')));
        if (digits.Length == 0)
        {
            return null;
        }

        return digits.All(char.IsAsciiDigit) ? digits : throw toError();
    }
}
