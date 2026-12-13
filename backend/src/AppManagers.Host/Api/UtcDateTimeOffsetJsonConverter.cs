using System.Text.Json;
using System.Text.Json.Serialization;

namespace AppManagers.Host.Api;

/// <summary>App gửi giờ kèm độ lệch +07:00, còn Npgsql chỉ ghi timestamptz với giờ UTC: đổi ngay khi đọc, không để từng API tự nhớ.</summary>
internal sealed class UtcDateTimeOffsetJsonConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetDateTimeOffset().ToUniversalTime();

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}
