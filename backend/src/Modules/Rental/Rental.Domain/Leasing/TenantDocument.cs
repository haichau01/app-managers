namespace Rental.Domain.Leasing;

/// <summary>Ảnh một mặt CCCD (mục 17.8, 17.9, anh_cccd). Mỗi khách mỗi mặt một ảnh; chụp lại thì ghi đè.</summary>
public sealed class TenantDocument
{
    public const int MaxContentBytes = 2 * 1024 * 1024;

    private TenantDocument()
    {
    }

    public static TenantDocument Create(long tenantId, DocumentSide side, byte[] content, DateTimeOffset now)
    {
        var document = new TenantDocument { TenantId = tenantId, Side = side, CreatedAt = now };
        document.Replace(content, now);
        return document;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public DocumentSide Side { get; private set; }

    public byte[] Content { get; private set; } = null!;

    /// <summary>Đọc từ chính nội dung ảnh, không tin kiểu do trình duyệt gửi.</summary>
    public string ContentType { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public void Replace(byte[] content, DateTimeOffset now)
    {
        if (content.Length > MaxContentBytes)
        {
            throw LeasingErrors.DocumentImageTooLarge();
        }

        ContentType = DetectContentType(content) ?? throw LeasingErrors.InvalidDocumentImage();
        Content = content;
        UpdatedAt = now;
    }

    // Những byte đầu cố định của từng loại ảnh. Chỉ trả đúng ba kiểu này nên trình duyệt không bao giờ chạy nội dung như trang web
    private static string? DetectContentType(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
        {
            return "image/jpeg";
        }

        if (content.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return "image/png";
        }

        return content.Length >= 12 && content.StartsWith("RIFF"u8) && content[8..12].SequenceEqual("WEBP"u8) ? "image/webp" : null;
    }
}
