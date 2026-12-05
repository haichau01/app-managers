namespace AppManagers.Host.Errors;

/// <summary>
/// Mã lỗi chung, ổn định để React tra câu tiếng Việt (mục 6 thiết kế source base).
/// Danh sách và ý nghĩa ở .claude/glossary.md, phần "Mã lỗi API chung".
/// </summary>
internal static class ErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string BadRequest = "BAD_REQUEST";
    public const string Unauthenticated = "UNAUTHENTICATED";
    public const string Forbidden = "FORBIDDEN";
    public const string OriginNotAllowed = "ORIGIN_NOT_ALLOWED";
    public const string NotFound = "NOT_FOUND";
    public const string MethodNotAllowed = "METHOD_NOT_ALLOWED";

    // Chỉ có giới hạn số lần thử đăng nhập, đổi mật khẩu (T21)
    public const string TooManyAttempts = "TOO_MANY_ATTEMPTS";
    public const string InternalError = "INTERNAL_ERROR";
    public const string OtherHttpError = "HTTP_ERROR";
}
