using System.Text.RegularExpressions;
using Rental.Domain.Common;

namespace Rental.Domain.Properties;

/// <summary>Mã ngắn của khu, đứng đầu mọi mã phiếu: KA-HD00001 (mục 17.9). Đặt một lần lúc tạo khu, không đổi (D24).</summary>
public static partial class PropertyCode
{
    public const int MaxLength = 4;

    /// <summary>Đứng giữa mã khu và loại mã: KA-PT00001.</summary>
    public const string Separator = "-";

    public const string InvalidCode = "INVALID_PROPERTY_CODE";

    // Mã người dùng đang thấy ở rửa xe: khu tên "HD" thì "HD-HD00001" dễ đọc nhầm (kế hoạch phòng trọ, L8)
    private static readonly HashSet<string> ReservedCodes = ["DH", "HD", "SP", "PT", "PC", "CQ", "PN", "PK", "TN", "NK", "KK", "TD", "TB"];

    internal static string Require(string code)
    {
        var normalized = code.Trim().ToUpperInvariant();
        if (!AllowedCode().IsMatch(normalized))
        {
            throw RentalErrors.Invalid(InvalidCode, "Mã ngắn phải có 2–4 chữ cái không dấu.");
        }

        if (ReservedCodes.Contains(normalized))
        {
            throw RentalErrors.Invalid(InvalidCode, $"Mã {normalized} đã dùng cho mã phiếu của app, chọn mã khác.");
        }

        return normalized;
    }

    [GeneratedRegex("^[A-Z]{2,4}$")]
    private static partial Regex AllowedCode();
}
