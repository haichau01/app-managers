using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AppManagers.Host.Api;

/// <summary>
/// Số lượng, phần trăm, giá vốn (decimal) đi trong JSON dạng chuỗi như "5.5" (K5, mục 7 thiết kế source base).
/// JavaScript đọc số JSON thành số thực, nên "0.1" gửi dạng số có thể thành 0.1000000000000000055; dạng chuỗi thì không.
/// </summary>
internal sealed class DecimalAsStringJsonConverter : JsonConverter<decimal>
{
    // Bỏ số 0 thừa ở cuối: cột numeric(5,2) đọc ra 10.00, gửi đi "10"
    private const string WithoutTrailingZeros = "0.############################";

    public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException("Số lẻ phải gửi dạng chuỗi, ví dụ \"5.5\".");
        }

        // Chỉ dấu chấm thập phân và dấu trừ (để miền báo đúng lỗi số âm); không nhận dấu phẩy, số mũ, khoảng trắng
        if (decimal.TryParse(reader.GetString(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
        {
            return value;
        }

        throw new JsonException("Số lẻ không đúng dạng, ví dụ \"5.5\".");
    }

    public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString(WithoutTrailingZeros, CultureInfo.InvariantCulture));
}
