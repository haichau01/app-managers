using Rental.Application.Billing;
using Rental.Domain.Leasing;

namespace Rental.Application.Leasing;

/// <param name="ServiceFeeIds">Các phí của khu áp dụng cho hợp đồng.</param>
/// <param name="WaterReading">Bắt buộc khi khu tính nước theo khối.</param>
public record LeaseInput(
    DateOnly? StartDate,
    DateOnly? EndDate,
    long? Rent,
    long? DepositAmount,
    int? OccupantCount,
    int? VehicleCount,
    IReadOnlyList<long>? ServiceFeeIds,
    decimal? ElectricityReading,
    decimal? WaterReading)
{
    internal LeaseTerms ToTerms() => LeaseTerms.Create(StartDate, EndDate, Rent, DepositAmount, OccupantCount, VehicleCount);
}

/// <param name="MainTenantId">Khách đã có; null thì tạo khách mới từ <paramref name="MainTenantName"/>.</param>
/// <param name="MainTenantName">Tên khách gõ thẳng ở form, ghi cùng lúc với hợp đồng.</param>
/// <param name="DepositFundId">Quỹ nhận tiền cọc; bỏ trống được khi chưa nhận cọc.</param>
/// <param name="DepositReceived">Số cọc nhận lúc tạo hợp đồng, có thể ít hơn tiền cọc (17.5 quy tắc 16); null là nhận đủ.</param>
/// <param name="DepositOccurredAt">Giờ nhận cọc khi ghi lùi ngày; null là bây giờ.</param>
public sealed record NewLeaseInput(
    string? IdempotencyKey,
    long? MainTenantId,
    string? MainTenantName,
    long? DepositFundId,
    long? DepositReceived,
    DateTimeOffset? DepositOccurredAt,
    DateOnly? StartDate,
    DateOnly? EndDate,
    long? Rent,
    long? DepositAmount,
    int? OccupantCount,
    int? VehicleCount,
    IReadOnlyList<long>? ServiceFeeIds,
    decimal? ElectricityReading,
    decimal? WaterReading)
    : LeaseInput(StartDate, EndDate, Rent, DepositAmount, OccupantCount, VehicleCount, ServiceFeeIds, ElectricityReading, WaterReading);

/// <param name="OccurredAt">Giờ nhận cọc khi ghi lùi ngày; null là bây giờ (17.5 quy tắc 16).</param>
public sealed record DepositInput(string? IdempotencyKey, long? Amount, long? FundId, DateTimeOffset? OccurredAt);

/// <param name="CoOccupants">Người ở cùng đã ghi tên; có thể ít hơn số người của hợp đồng.</param>
/// <param name="DepositAmount">Tiền cọc ghi ở hợp đồng.</param>
/// <param name="DepositHeld">Cọc đang giữ (17.5 quy tắc 19); thấp hơn khi phiếu nhận cọc đã huỷ.</param>
/// <param name="MoveInReading">Chỉ số lúc vào, sửa được cùng hợp đồng khi chưa có hoá đơn.</param>
/// <param name="DebtAmount">Còn nợ của mọi hoá đơn, cả hoá đơn không có trong <paramref name="Bills"/>.</param>
/// <param name="Bills">Hoá đơn chưa huỷ, mới nhất trước, tối đa 12 kỳ. Có hoá đơn thì không sửa được ngày vào, chỉ số lúc vào.</param>
public sealed record LeaseView(
    long Id,
    TenantSummary MainTenant,
    IReadOnlyList<TenantSummary> CoOccupants,
    DateOnly StartDate,
    DateOnly? EndDate,
    long Rent,
    long DepositAmount,
    long DepositHeld,
    int OccupantCount,
    int VehicleCount,
    IReadOnlyList<LeaseServiceFeeView> ServiceFees,
    PreviousReadingView MoveInReading,
    MeterReadingView LatestReading,
    long DebtAmount,
    IReadOnlyList<LeaseBillView> Bills);

public sealed record LeaseServiceFeeView(long Id, string Name);

/// <param name="ElectricityUsage">Tiêu thụ so với lần chốt trước; null khi là lần chốt lúc nhận phòng.</param>
public sealed record MeterReadingView(
    DateOnly ReadOn, decimal ElectricityReading, decimal? WaterReading, decimal? ElectricityUsage, decimal? WaterUsage);
