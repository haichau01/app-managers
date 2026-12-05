namespace AppManagers.Host.Auth;

/// <summary>Cookie chứa mã phiên (mục 16.1): HttpOnly, Secure, SameSite=Lax, không đặt Domain (mục 16.4).</summary>
internal static class SessionCookie
{
    // Tiền tố __Host- buộc trình duyệt chỉ nhận cookie có Secure, Path=/ và không có Domain,
    // nên trang khác cùng mạng không ghi đè được cookie phiên
    public const string Name = "__Host-session";

    // Hạn thật do máy chủ giữ (30 ngày không dùng, mục 9.3); cookie để lâu hơn để không hết trước khi phiên hết
    private static readonly TimeSpan CookieLifetime = TimeSpan.FromDays(365);

    public static void Write(HttpResponse response, string sessionToken) =>
        response.Cookies.Append(Name, sessionToken, CreateOptions(DateTimeOffset.UtcNow + CookieLifetime));

    public static void Delete(HttpResponse response) => response.Cookies.Delete(Name, CreateOptions(expires: null));

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    // Secure luôn bật: app chỉ chạy qua HTTPS (Caddy); trình duyệt vẫn nhận cookie Secure ở http://localhost khi lập trình
    private static CookieOptions CreateOptions(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Lax,
        Path = "/",
        Expires = expires,
        IsEssential = true,
    };
}
