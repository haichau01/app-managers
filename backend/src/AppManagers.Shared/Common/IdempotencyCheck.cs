namespace AppManagers.Shared.Common;

/// <summary>
/// Chống ghi trùng cho phiếu của mọi module: thu nợ, phiếu kho, phiếu quỹ của rửa xe, phiếu của phòng trọ
/// (mục 5 thiết kế source base, bảng "Chống trùng"). Use case khoá mã rồi tìm phiếu đã ghi: nội dung giống hệt thì trả kết quả cũ (NT19), khác thì từ chối kèm phiếu đã ghi (N31, trường hợp 42).
/// </summary>
public static class IdempotencyCheck
{
    public const string InvalidKeyCode = "INVALID_IDEMPOTENCY_KEY";
    public const string KeyReusedCode = "IDEMPOTENCY_KEY_REUSED";

    /// <summary>Tên các trường kèm lỗi <see cref="KeyReusedCode"/>, để app mở phiếu đã ghi (nút Xem phiếu).</summary>
    public const string DocumentIdDetail = "documentId";
    public const string DocumentCodeDetail = "documentCode";

    /// <summary>Mã do app sinh khi mở form; dạng UUID để hai máy không trùng nhau (4.3).</summary>
    public static void EnsureValidKey(string key)
    {
        if (!Guid.TryParseExact(key, "D", out _))
        {
            throw new BusinessRuleException(BusinessRuleKind.Invalid, InvalidKeyCode, "Mã chống trùng không hợp lệ.");
        }
    }

    /// <summary>So phần người dùng gửi, đã chuẩn hoá; không so phần máy chủ tự tính như mã phiếu, giờ ghi.</summary>
    public static void EnsureSameContent<TContent>(TContent sent, TContent recorded, long documentId, string documentCode)
        where TContent : IEquatable<TContent>
    {
        if (sent.Equals(recorded))
        {
            return;
        }

        throw new BusinessRuleException(
            BusinessRuleKind.Conflict,
            KeyReusedCode,
            $"Phiếu này đã được ghi với nội dung khác ({documentCode}). Muốn ghi phiếu khác, hãy tạo phiếu mới.",
            new Dictionary<string, object?> { [DocumentIdDetail] = documentId, [DocumentCodeDetail] = documentCode });
    }
}
