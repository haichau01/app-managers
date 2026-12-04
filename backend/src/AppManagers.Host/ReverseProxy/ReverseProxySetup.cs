using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace AppManagers.Host.ReverseProxy;

internal static class ReverseProxySetup
{
    private const string InvalidAddressMessage =
        $"{ReverseProxyOptions.SectionName}:{nameof(ReverseProxyOptions.TrustedProxies)} phải là địa chỉ IP viết đầy đủ.";

    public static IServiceCollection AddReverseProxySupport(this IServiceCollection services, IConfiguration configuration)
    {
        // Cấu hình sai thì app không khởi động, thay vì lỗi lúc đang bán (mục 4 thiết kế source base)
        services.AddOptions<ReverseProxyOptions>()
            .Bind(configuration.GetSection(ReverseProxyOptions.SectionName))
            .Validate(options => options.HasOnlyValidAddresses(), InvalidAddressMessage)
            .ValidateOnStart();

        services.AddOptions<ForwardedHeadersOptions>()
            .Configure<IOptions<ReverseProxyOptions>>((forwarded, reverseProxy) =>
            {
                // Bỏ mặc định tin localhost: chỉ tin đúng địa chỉ đã cấu hình
                forwarded.KnownProxies.Clear();
                forwarded.KnownIPNetworks.Clear();

                // Không có địa chỉ nào thì không đọc header nào: khi hai danh sách cùng rỗng,
                // ASP.NET Core tin header của mọi máy
                if (reverseProxy.Value.TrustedProxies.Count == 0)
                {
                    forwarded.ForwardedHeaders = ForwardedHeaders.None;
                    return;
                }

                // Caddy giữ nguyên Host của trình duyệt, nên chỉ cần địa chỉ người gửi và https
                forwarded.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                foreach (var address in reverseProxy.Value.TrustedProxies)
                {
                    forwarded.KnownProxies.Add(IPAddress.Parse(address));
                }
            });

        return services;
    }
}
