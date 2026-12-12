namespace Rental.Domain.Leasing;

/// <summary>Phí dịch vụ của khu áp dụng cho hợp đồng (mục 17.9, phi_cua_hop_dong). Đơn giá lấy ở khu lúc tạo hoá đơn.</summary>
public sealed class LeaseServiceFee
{
    private LeaseServiceFee()
    {
    }

    public static LeaseServiceFee Create(long leaseId, long serviceFeeId, DateTimeOffset now) =>
        new() { LeaseId = leaseId, ServiceFeeId = serviceFeeId, CreatedAt = now };

    public long Id { get; private set; }

    public long LeaseId { get; private set; }

    public long ServiceFeeId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
