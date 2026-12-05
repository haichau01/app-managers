using AppManagers.Shared.Auth;
using AppManagers.Shared.Settings.Application;

namespace AppManagers.Host.Settings;

/// <summary>Thông tin tiệm (F37, M20): chỉ chủ tiệm (bảng 2.2). Riêng tên tiệm mở cho M01.</summary>
internal static class SettingsEndpoints
{
    public static IEndpointRouteBuilder MapSettingsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var settings = endpoints.MapGroup("/api/settings");

        // M01 hiện tên tiệm trước khi đăng nhập; chỉ trả tên, không trả địa chỉ hay số điện thoại
        settings.MapGet("/shop-name", GetShopNameAsync).AllowAnonymous();

        var ownerOnly = settings.MapGroup("").RequireAuthorization(AuthorizationPolicies.Owner);
        ownerOnly.MapGet("/shop", GetShopAsync);
        ownerOnly.MapPut("/shop", UpdateShopAsync);

        return endpoints;
    }

    private static async Task<ShopNameResponse> GetShopNameAsync(ShopSettingsService service, CancellationToken cancellationToken)
    {
        // Chưa chạy init thì chưa có tên: M01 không hiện tên, vẫn mở được
        var shop = await service.GetAsync(cancellationToken);
        return new ShopNameResponse(shop?.Name);
    }

    private static async Task<IResult> GetShopAsync(ShopSettingsService service, CancellationToken cancellationToken)
    {
        var shop = await service.GetAsync(cancellationToken);
        return shop is null ? Results.NotFound() : Results.Ok(shop);
    }

    private static async Task<IResult> UpdateShopAsync(ShopBody body, ShopSettingsService service, CancellationToken cancellationToken)
    {
        // Thiếu tên thì coi như để trống: miền báo "Tên tiệm không được trống"
        await service.UpdateAsync(new UpdateShopSettingsRequest(body.Name ?? "", body.Address, body.Phone), cancellationToken);
        return Results.NoContent();
    }

    internal sealed record ShopBody(string? Name, string? Address, string? Phone);

    internal sealed record ShopNameResponse(string? Name);
}
