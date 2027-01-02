using System.Net;
using System.Text.Json;

namespace AppManagers.IntegrationTests.Http;

/// <summary>Xoá, khôi phục qua Thùng rác như app: xem bảng ảnh hưởng rồi gửi lại dấu của bảng đó.</summary>
internal static class TrashTestClient
{
    public const string CarWashTrash = "/api/car-wash/trash";

    public static string RentalTrash(long propertyId) => $"/api/rental/properties/{propertyId}/trash";

    public static Task<HttpResponseMessage> PreviewAsync(ApiTestClient client, string trashPath, string kind, long entityId) =>
        client.GetAsync($"{trashPath}/deletion-impact?kind={kind}&entityId={entityId}");

    /// <summary>Bị chặn ngay từ bảng ảnh hưởng thì trả lời đó.</summary>
    public static async Task<HttpResponseMessage> DeleteAsync(ApiTestClient client, string trashPath, string kind, long entityId)
    {
        var preview = await PreviewAsync(client, trashPath, kind, entityId);
        if (!preview.IsSuccessStatusCode)
        {
            return preview;
        }

        using var impact = JsonDocument.Parse(await preview.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return await client.SendAsync(HttpMethod.Post, trashPath, new
        {
            kind,
            entityId,
            confirmedName = impact.RootElement.GetProperty("name").GetString(),
            fingerprint = impact.RootElement.GetProperty("fingerprint").GetString(),
        });
    }

    public static async Task<JsonElement> DeleteAndGetImpactAsync(ApiTestClient client, string trashPath, string kind, long entityId)
    {
        var preview = await PreviewAsync(client, trashPath, kind, entityId);
        Assert.True(preview.IsSuccessStatusCode, await preview.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var impact = JsonDocument.Parse(await preview.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).RootElement;
        var deleted = await DeleteAsync(client, trashPath, kind, entityId);
        Assert.True(deleted.StatusCode == HttpStatusCode.NoContent, await deleted.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return impact;
    }

    public static async Task<long> FindEntryIdAsync(ApiTestClient client, string trashPath, string name) =>
        (await client.GetJsonAsync(trashPath)).EnumerateArray()
            .First(item => item.GetProperty("name").GetString() == name).GetProperty("id").GetInt64();

    public static async Task<HttpResponseMessage> RestoreAsync(ApiTestClient client, string trashPath, string name)
    {
        var path = $"{trashPath}/{await FindEntryIdAsync(client, trashPath, name)}";
        var preview = await client.GetAsync($"{path}/restore-impact");
        if (!preview.IsSuccessStatusCode)
        {
            return preview;
        }

        using var impact = JsonDocument.Parse(await preview.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return await client.SendAsync(HttpMethod.Post, $"{path}/restore", new { fingerprint = impact.RootElement.GetProperty("fingerprint").GetString() });
    }

    public static async Task<HttpResponseMessage> PurgeAsync(ApiTestClient client, string trashPath, string name) =>
        await client.SendAsync(
            HttpMethod.Delete, $"{trashPath}/{await FindEntryIdAsync(client, trashPath, name)}?confirmedName={Uri.EscapeDataString(name)}");
}
