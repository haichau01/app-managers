namespace AppManagers.Shared.Auth;

/// <summary>Tên claim riêng của phiên đăng nhập; Host ghi, module đọc (ví dụ tìm máy đang bán khi đồng bộ đơn ngoại tuyến).</summary>
public static class SessionClaimTypes
{
    /// <summary>Id phiên của máy này (bảng user_sessions).</summary>
    public const string SessionId = "session_id";
}
