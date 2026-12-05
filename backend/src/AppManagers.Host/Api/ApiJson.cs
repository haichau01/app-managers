using System.Text.Json;
using System.Text.Json.Serialization;

namespace AppManagers.Host.Api;

internal static class ApiJson
{
    // Giá trị enum trong JSON giống trong cơ sở dữ liệu: chữ hoa tiếng Anh, ví dụ OWNER (từ vựng, phần "Giá trị enum")
    public static IServiceCollection AddApiJson(this IServiceCollection services) =>
        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper)));
}
