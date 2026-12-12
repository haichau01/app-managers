using AppManagers.Shared.Common;
using Rental.Domain.Common;

namespace Rental.Domain.Properties;

/// <summary>Phần nhập được của phòng (PF02, PM05), đã kiểm tra.</summary>
public sealed record RoomDetails
{
    public const int MaxCodeLength = 20;
    public const int MaxOccupantLimit = 99;

    public const string InvalidRoomCodeCode = "INVALID_ROOM_CODE";
    public const string InvalidRentCode = "INVALID_RENT";
    public const string InvalidMaxOccupantsCode = "INVALID_MAX_OCCUPANTS";

    private RoomDetails()
    {
    }

    public string Code { get; private init; } = null!;

    public long Rent { get; private init; }

    public int MaxOccupants { get; private init; }

    public static RoomDetails Create(string code, long? rent, int? maxOccupants) => new()
    {
        Code = RequireCode(code),
        Rent = PriceRules.RequirePrice(rent, InvalidRentCode, "Giá thuê"),
        MaxOccupants = maxOccupants is >= 1 and <= MaxOccupantLimit
            ? maxOccupants.Value
            : throw RentalErrors.Invalid(InvalidMaxOccupantsCode, $"Số người tối đa phải từ 1 đến {MaxOccupantLimit}."),
    };

    private static string RequireCode(string code)
    {
        var normalized = NameRules.Normalize(code);
        return normalized.Length is >= 1 and <= MaxCodeLength
            ? normalized
            : throw RentalErrors.Invalid(InvalidRoomCodeCode, $"Mã phòng không được trống và tối đa {MaxCodeLength} ký tự.");
    }
}
