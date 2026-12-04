namespace CarWash.Infrastructure.Configurations.Common;

/// <summary>
/// Ràng buộc huỷ dùng chung cho các phiếu của CarWash, viết theo tên cột trong cơ sở dữ liệu.
/// CHECK cho qua khi biểu thức ra NULL, nên so cột có thể trống phải dùng IS NULL hoặc IS NOT DISTINCT FROM.
/// </summary>
internal static class CancellationChecks
{
    /// <summary>
    /// Phiếu đã huỷ có đủ lý do, người huỷ, giờ huỷ; phiếu còn hiệu lực thì không có (mục 9.3, "Khi huỷ").
    /// </summary>
    public const string CancellationMatchesStatus =
        "(status = 'CANCELLED' AND cancel_reason IS NOT NULL AND cancelled_by_id IS NOT NULL AND cancelled_at IS NOT NULL)"
        + " OR (status <> 'CANCELLED' AND cancel_reason IS NULL AND cancelled_by_id IS NULL AND cancelled_at IS NULL)";
}
