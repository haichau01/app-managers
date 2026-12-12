using System.Text.Json;
using AppManagers.Shared.Common;

namespace Rental.Application.Common;

/// <summary>
/// Đổi enum của Domain sang chữ ở kiểu vào, ra (PER_ROOM), vì Rental.Api không tham chiếu Domain. Cùng dạng với cơ sở dữ liệu.
/// </summary>
internal static class EnumNames
{
    private const string InvalidChoiceCode = "INVALID_CHOICE";

    public static string Of<TEnum>(TEnum value)
        where TEnum : struct, Enum =>
        JsonNamingPolicy.SnakeCaseUpper.ConvertName(value.ToString());

    /// <param name="fieldDescription">Tên ô, để báo khi người dùng chưa chọn.</param>
    public static TEnum Parse<TEnum>(string? name, string fieldDescription)
        where TEnum : struct, Enum
    {
        foreach (var value in Enum.GetValues<TEnum>())
        {
            if (Of(value) == name)
            {
                return value;
            }
        }

        throw new BusinessRuleException(BusinessRuleKind.Invalid, InvalidChoiceCode, $"Chọn {fieldDescription}.");
    }
}
