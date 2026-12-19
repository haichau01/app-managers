using AppManagers.Shared.Common;

namespace AppManagers.Shared.Records;

/// <summary>Chữ cần tìm trong nhật ký, dùng chung cho mọi module: khớp việc, tên người hoặc giá trị trước, sau.</summary>
/// <param name="Text">Đã bỏ dấu, viết thường, bỏ dấu chấm và phẩy để "280.000" khớp số 280000 đã ghi.</param>
/// <param name="Actions">Các việc có tên tiếng Việt khớp chữ tìm; React gửi lên vì tên việc chỉ có ở giao diện.</param>
public sealed record AuditLogSearch(string Text, IReadOnlyList<string> Actions)
{
    /// <summary>Null khi không gõ gì để tìm.</summary>
    public static AuditLogSearch? Of(string? text, IReadOnlyList<string> actions)
    {
        var searched = DiacriticsRemover.ToUnaccentedLowercase(text ?? string.Empty)
            .Replace(".", string.Empty, StringComparison.Ordinal)
            .Replace(",", string.Empty, StringComparison.Ordinal)
            .Trim();

        return searched.Length == 0 ? null : new AuditLogSearch(searched, actions);
    }
}
