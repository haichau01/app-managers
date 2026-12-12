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

/// <param name="DepositFundId">Quỹ nhận tiền cọc; bỏ trống được khi tiền cọc là 0.</param>
public sealed record NewLeaseInput(
    string? IdempotencyKey,
    long? MainTenantId,
    long? DepositFundId,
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

public sealed record DepositInput(string? IdempotencyKey, long? Amount, long? FundId);

/// <param name="CoOccupants">Người ở cùng đã ghi tên; có thể ít hơn số người của hợp đồng.</param>
/// <param name="DepositAmount">Tiền cọc ghi ở hợp đồng.</param>
/// <param name="DepositHeld">Cọc đang giữ (17.5 quy tắc 19); thấp hơn khi phiếu nhận cọc đã huỷ.</param>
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
    MeterReadingView LatestReading);

public sealed record LeaseServiceFeeView(long Id, string Name);

public sealed record MeterReadingView(DateOnly ReadOn, decimal ElectricityReading, decimal? WaterReading);
