namespace CarWash.Application.Receivables;

/// <summary>Một khách ở M21, cho cả hai vai trò. Chưa có số nợ (giai đoạn 3).</summary>
public sealed record CustomerSummary(
    long Id,
    string Name,
    string? Phone,
    string? LicensePlate,
    bool CanOweDebt,
    bool IsActive);
