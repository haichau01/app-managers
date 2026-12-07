namespace CarWash.Infrastructure.Configurations.Common;

/// <summary>
/// Ràng buộc giảm giá dùng chung cho hàng hoá và dòng đơn (cùng tên cột discount_*).
/// CHECK cho qua khi biểu thức ra NULL, nên so cột có thể trống phải dùng IS NULL hoặc IS NOT DISTINCT FROM.
/// </summary>
internal static class DiscountChecks
{
    /// <summary>Giảm theo tiền thì có số tiền, theo phần trăm thì có phần trăm, không giảm thì không có gì (mục 9.3, san_pham).</summary>
    public const string DiscountMatchesType =
        "(discount_type IS NOT DISTINCT FROM 'AMOUNT') = (discount_amount IS NOT NULL)"
        + " AND (discount_type IS NOT DISTINCT FROM 'PERCENT') = (discount_percent IS NOT NULL)";

    public const string DiscountValuesInRange =
        "(discount_amount IS NULL OR discount_amount >= 0) AND (discount_percent IS NULL OR discount_percent BETWEEN 0 AND 100)";
}
