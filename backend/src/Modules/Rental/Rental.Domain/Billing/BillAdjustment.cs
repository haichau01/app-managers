using AppManagers.Shared.Common;
using Rental.Domain.Common;

namespace Rental.Domain.Billing;

/// <summary>Khoản cộng hoặc khoản trừ người dùng ghi thêm vào hoá đơn (PF04), đã kiểm tra.</summary>
public sealed record BillAdjustment
{
    private BillAdjustment()
    {
    }

    public BillLineKind Kind { get; private init; }

    public string Description { get; private init; } = null!;

    public long Amount { get; private init; }

    public static BillAdjustment CreateAddition(string? description, long? amount) => Create(BillLineKind.Addition, description, amount);

    public static BillAdjustment CreateDeduction(string? description, long? amount) => Create(BillLineKind.Deduction, description, amount);

    private static BillAdjustment Create(BillLineKind kind, string? description, long? amount)
    {
        var normalized = NameRules.Normalize(description);
        return normalized.Length is > 0 and <= BillLine.MaxDescriptionLength && amount is > 0 and <= PriceRules.MaxPrice
            ? new BillAdjustment { Kind = kind, Description = normalized, Amount = amount.Value }
            : throw BillingErrors.InvalidAdjustment();
    }
}
