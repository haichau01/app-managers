namespace CarWash.Application.Cashbook;

/// <summary>Một loại chi ở M14 và M20.</summary>
public sealed record ExpenseTypeSummary(long Id, string Name, bool IsActive);
