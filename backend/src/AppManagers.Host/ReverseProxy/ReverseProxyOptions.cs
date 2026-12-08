using System.Net;

namespace AppManagers.Host.ReverseProxy;

/// <summary>
/// App chạy sau Caddy (mục 6 thiết kế source base). Chỉ tin header X-Forwarded-* từ đúng địa chỉ của Caddy,
/// nếu không ai trong mạng cũng giả được địa chỉ người gửi và https.
/// </summary>
internal sealed class ReverseProxyOptions
{
    public const string SectionName = "ReverseProxy";

    /// <summary>
    /// Địa chỉ IP của Caddy. Để trống khi chạy thẳng, không qua Caddy (dotnet run lúc lập trình):
    /// khi đó app bỏ qua mọi header X-Forwarded-*.
    /// </summary>
    public List<string> TrustedProxies { get; init; } = [];

    /// <summary>
    /// Dải địa chỉ của proxy không có IP cố định, ví dụ "10.0.0.0/8" khi chạy trên Render.
    /// Chỉ dùng khi máy khác không gửi thẳng tới app được, ngoài proxy đó.
    /// </summary>
    public List<string> TrustedNetworks { get; init; } = [];

    /// <summary>
    /// Chỉ nhận địa chỉ viết đầy đủ. IPAddress.TryParse nhận cả "172.30.10" (thành 172.30.0.10),
    /// nên gõ thiếu một số sẽ làm app lặng lẽ tin nhầm địa chỉ.
    /// </summary>
    public bool HasOnlyValidAddresses() =>
        TrustedProxies.TrueForAll(IsFullIpAddress) && TrustedNetworks.TrueForAll(IsFullNetwork);

    private static bool IsFullIpAddress(string address) =>
        IPAddress.TryParse(address, out var parsed) && parsed.ToString() == address;

    private static bool IsFullNetwork(string network) =>
        IPNetwork.TryParse(network, out var parsed) && parsed.ToString() == network;
}
