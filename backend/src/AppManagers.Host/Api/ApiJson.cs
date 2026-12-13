using System.Text.Json;
using System.Text.Json.Serialization;

namespace AppManagers.Host.Api;

internal static class ApiJson
{
    // Giá trị enum trong JSON giống trong cơ sở dữ liệu: chữ hoa tiếng Anh, ví dụ OWNER (từ vựng, phần "Giá trị enum").
    // Không nhận số: số lạ như "role": 7 không có trong enum, sẽ lọt tới cơ sở dữ liệu và thành lỗi 500 thay vì 400
    public static IServiceCollection AddApiJson(this IServiceCollection services) =>
        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper, allowIntegerValues: false));
            options.SerializerOptions.Converters.Add(new DecimalAsStringJsonConverter());
            options.SerializerOptions.Converters.Add(new UtcDateTimeOffsetJsonConverter());
        });
}
