using System.Text.Json;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace AppManagers.Host.Backup;

/// <summary>
/// Đọc yêu cầu multipart có phần JSON đứng trước, file đứng sau. Không dùng IFormFile vì nó nhận hết file rồi mới chạy:
/// ở đây mật khẩu được kiểm tra trước khi nhận file, và file đọc tới đâu giải mã tới đó (mục 16.5).
/// </summary>
internal static class BackupUpload
{
    private const int MaxBodyCharacters = 16 * 1024;

    /// <returns>Null khi yêu cầu sai dạng.</returns>
    public static async Task<(TBody Body, Stream File)?> ReadAsync<TBody>(HttpRequest request, CancellationToken cancellationToken)
        where TBody : class
    {
        if (!MediaTypeHeaderValue.TryParse(request.ContentType, out var contentType)
            || contentType.MediaType != "multipart/form-data"
            || HeaderUtilities.RemoveQuotes(contentType.Boundary).Value is not { Length: > 0 } boundary)
        {
            return null;
        }

        var reader = new MultipartReader(boundary, request.Body);
        if (await reader.ReadNextSectionAsync(cancellationToken) is not { } bodySection)
        {
            return null;
        }

        // Giới hạn riêng: giới hạn của cả yêu cầu là cho file
        bodySection.Body = new FileBufferingReadStream(bodySection.Body, MaxBodyCharacters, MaxBodyCharacters, Path.GetTempPath);
        TBody? body;
        try
        {
            var options = request.HttpContext.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
            body = await JsonSerializer.DeserializeAsync<TBody>(bodySection.Body, options, cancellationToken);
        }
        catch (JsonException)
        {
            return null;
        }

        return body is not null && await reader.ReadNextSectionAsync(cancellationToken) is { } fileSection
            ? (body, fileSection.Body)
            : null;
    }
}
