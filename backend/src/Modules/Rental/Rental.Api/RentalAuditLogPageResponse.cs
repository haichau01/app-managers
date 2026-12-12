using System.Text.Json;
using Rental.Application.Records;

namespace Rental.Api;

internal sealed record RentalAuditLogPageResponse(IReadOnlyList<RentalAuditLogEntryResponse> Items, long? NextBefore)
{
    public static RentalAuditLogPageResponse Of(RentalAuditLogPage page) =>
        new([.. page.Items.Select(RentalAuditLogEntryResponse.Of)], page.NextBeforeId);
}

internal sealed record RentalAuditLogEntryResponse(
    long Id,
    DateTimeOffset CreatedAt,
    string PropertyName,
    string UserFullName,
    string Action,
    string EntityType,
    long EntityId,
    JsonElement? OldValues,
    JsonElement? NewValues)
{
    public static RentalAuditLogEntryResponse Of(RentalAuditLogEntry entry) => new(
        entry.Id,
        entry.CreatedAt,
        entry.PropertyName,
        entry.UserFullName,
        entry.Action,
        entry.EntityType,
        entry.EntityId,
        ParseJson(entry.OldValues),
        ParseJson(entry.NewValues));

    // Gửi thành đối tượng để React đọc từng trường, không phải chuỗi lồng chuỗi
    private static JsonElement? ParseJson(string? json) => json is null ? null : JsonSerializer.Deserialize<JsonElement>(json);
}
