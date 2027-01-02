namespace AppManagers.Shared.Trash;

/// <summary>Người dùng đã xem đúng bảng ảnh hưởng và gõ lại đúng tên chưa; dùng chung cho mọi module (mục 4.12).</summary>
public static class DeletionConfirmation
{
    /// <param name="fingerprint">Dấu của bảng ảnh hưởng người dùng đã xem.</param>
    /// <param name="confirmedName">Chỉ cần khi mục đã có dữ liệu.</param>
    public static void EnsureConfirmed(DeletionImpact impact, string? confirmedName, string? fingerprint)
    {
        EnsureSeen(impact, fingerprint);
        if (impact.IsUsed)
        {
            EnsureSameName(impact.Name, confirmedName);
        }
    }

    public static void EnsureSeen(DeletionImpact impact, string? fingerprint)
    {
        if (impact.Fingerprint != fingerprint)
        {
            throw TrashErrors.ImpactChanged();
        }
    }

    public static void EnsureSameName(string name, string? confirmedName)
    {
        if (!string.Equals(confirmedName?.Trim(), name, StringComparison.OrdinalIgnoreCase))
        {
            throw TrashErrors.NameMismatch();
        }
    }
}
