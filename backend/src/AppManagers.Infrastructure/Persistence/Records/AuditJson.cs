using System.Text.Json;
using System.Text.Json.Serialization;

namespace AppManagers.Infrastructure.Persistence.Records;

/// <summary>Giá trị trước, sau của nhật ký thành JSON, cùng một dạng cho nhật ký chung và nhật ký của module.</summary>
public static class AuditJson
{
    // Tên trường JSON giống API (camelCase); enum ghi bằng chữ như trong cơ sở dữ liệu (OWNER, BANK_TRANSFER), không ghi số
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper) },
    };

    public static string? From(object? values) =>
        values is null ? null : JsonSerializer.Serialize(values, JsonOptions);
}
