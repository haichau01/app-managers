namespace CarWash.Infrastructure.Configurations.Common;

/// <summary>
/// Ràng buộc CHECK dùng ở nhiều bảng của CarWash, viết theo tên cột trong cơ sở dữ liệu.
/// CHECK cho qua khi biểu thức ra NULL, nên so cột có thể trống phải dùng IS NULL hoặc IS NOT DISTINCT FROM.
/// </summary>
internal static class DocumentChecks
{
    /// <summary>
    /// Phiếu đã huỷ có đủ lý do, người huỷ, giờ huỷ; phiếu còn hiệu lực thì không có (mục 9.3, "Khi huỷ").
    /// </summary>
    public const string CancellationMatchesStatus =
        "(status = 'CANCELLED' AND cancel_reason IS NOT NULL AND cancelled_by_id IS NOT NULL AND cancelled_at IS NOT NULL)"
        + " OR (status <> 'CANCELLED' AND cancel_reason IS NULL AND cancelled_by_id IS NULL AND cancelled_at IS NULL)";

    /// <summary>Giảm theo tiền thì có số tiền, theo phần trăm thì có phần trăm, không giảm thì không có gì (mục 9.3, san_pham).</summary>
    public const string DiscountMatchesType =
        "(discount_type IS NOT DISTINCT FROM 'AMOUNT') = (discount_amount IS NOT NULL)"
        + " AND (discount_type IS NOT DISTINCT FROM 'PERCENT') = (discount_percent IS NOT NULL)";

    public const string DiscountValuesInRange =
        "(discount_amount IS NULL OR discount_amount >= 0) AND (discount_percent IS NULL OR discount_percent BETWEEN 0 AND 100)";
}
