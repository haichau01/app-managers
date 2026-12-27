using AppManagers.Shared.Common;

namespace CarWash.Domain.Cashbook;

/// <summary>Loại chi của phiếu chi tay (mục 9.3, loai_chi; F52). Không xoá, chỉ ngừng dùng, để báo cáo cũ còn đúng.</summary>
public sealed class ExpenseType
{
    public const int MaxNameLength = 50;

    private ExpenseType()
    {
    }

    public long Id { get; private set; }

    public string Name { get; private set; } = null!;

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static ExpenseType Create(string name, DateTimeOffset now) => new()
    {
        Name = ValidName(name),
        IsActive = true,
        CreatedAt = now,
        UpdatedAt = now,
    };

    public void Rename(string name, DateTimeOffset now)
    {
        Name = ValidName(name);
        UpdatedAt = now;
    }

    public void Deactivate(DateTimeOffset now)
    {
        IsActive = false;
        UpdatedAt = now;
    }

    public void Activate(DateTimeOffset now)
    {
        IsActive = true;
        UpdatedAt = now;
    }

    private static string ValidName(string name) => NameRules.RequireName(name, MaxNameLength, "Tên loại chi");
}
