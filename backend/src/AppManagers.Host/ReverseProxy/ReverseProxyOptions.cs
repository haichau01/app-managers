using System.Net;

namespace AppManagers.Host.ReverseProxy;

/// <summary>
/// App chạy sau Caddy (mục 6 thiết kế source base). Chỉ tin header X-Forwarded-* từ đúng địa chỉ của Caddy,
/// nếu không ai trong mạng cũng giả được địa chỉ người gửi và https.
/// </summary>
internal sealed class ReverseProxyOptions
{
    public const string SectionName = "ReverseProxy";

    /// <summary>Địa chỉ IP của Caddy. Để trống khi chạy thẳng, không qua Caddy (dotnet run lúc lập trình).</summary>
    public List<string> TrustedProxies { get; init; } = [];

    public bool HasOnlyValidAddresses() => TrustedProxies.TrueForAll(address => IPAddress.TryParse(address, out _));
}
