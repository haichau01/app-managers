using Rental.Domain.Common;
using Rental.Domain.Properties;

namespace Rental.Domain.Leasing;

/// <summary>Phần nhập được của hợp đồng (PF09, PM07), đã kiểm tra.</summary>
public sealed record LeaseTerms
{
    public const int MaxCount = 99;

    private LeaseTerms()
    {
    }

    public DateOnly StartDate { get; private init; }

    /// <summary>Null là không ghi thời hạn.</summary>
    public DateOnly? EndDate { get; private init; }

    /// <summary>Đồng mỗi tháng; hoá đơn lấy giá này, không lấy giá niêm yết của phòng.</summary>
    public long Rent { get; private init; }

    public long DepositAmount { get; private init; }

    public int OccupantCount { get; private init; }

    public int VehicleCount { get; private init; }

    public static LeaseTerms Create(
        DateOnly? startDate, DateOnly? endDate, long? rent, long? depositAmount, int? occupantCount, int? vehicleCount) => new()
        {
            StartDate = startDate is { } start && !(endDate < start) ? start : throw LeasingErrors.InvalidLeaseDates(),
            EndDate = endDate,
            Rent = PriceRules.RequirePrice(rent, RoomDetails.InvalidRentCode, "Giá thuê"),
            DepositAmount = PriceRules.RequirePrice(depositAmount, LeasingErrors.InvalidDepositCode, "Tiền cọc"),
            OccupantCount = occupantCount is >= 1 and <= MaxCount ? occupantCount.Value : throw LeasingErrors.InvalidOccupantCount(),
            VehicleCount = vehicleCount is >= 0 and <= MaxCount ? vehicleCount.Value : throw LeasingErrors.InvalidVehicleCount(),
        };
}
