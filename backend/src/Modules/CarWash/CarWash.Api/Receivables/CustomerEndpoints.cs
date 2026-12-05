using AppManagers.Shared.Auth;
using CarWash.Application.Receivables;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Receivables;

/// <summary>
/// Khách hàng (F40, M21). Cả hai vai trò xem, thêm, sửa tên, số điện thoại, biển số; cho phép nợ và ngừng dùng chỉ chủ tiệm (bảng 2.2).
/// </summary>
internal static class CustomerEndpoints
{
    public static IEndpointRouteBuilder MapCustomerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var customers = endpoints.MapGroup("/customers");

        customers.MapGet("", ListAsync);
        customers.MapGet("/{customerId:long}", GetAsync);
        customers.MapPost("", CreateAsync);
        customers.MapPut("/{customerId:long}", UpdateAsync);

        var ownerOnly = customers.MapGroup("/{customerId:long}").RequireAuthorization(AuthorizationPolicies.Owner);
        ownerOnly.MapPost("/allow-debt", AllowDebtAsync);
        ownerOnly.MapPost("/disallow-debt", DisallowDebtAsync);
        ownerOnly.MapPost("/deactivate", DeactivateAsync);
        ownerOnly.MapPost("/activate", ActivateAsync);

        return endpoints;
    }

    private static Task<IReadOnlyList<CustomerSummary>> ListAsync(string? search, CustomerService service, CancellationToken cancellationToken) =>
        service.ListAsync(search, cancellationToken);

    private static Task<CustomerSummary> GetAsync(long customerId, CustomerService service, CancellationToken cancellationToken) =>
        service.GetAsync(customerId, cancellationToken);

    private static async Task<IResult> CreateAsync(CustomerBody body, CustomerService service, CancellationToken cancellationToken)
    {
        var customerId = await service.CreateAsync(body.ToInput(), cancellationToken);
        return Results.Created($"/api/car-wash/customers/{customerId}", new { Id = customerId });
    }

    private static async Task<IResult> UpdateAsync(long customerId, CustomerBody body, CustomerService service, CancellationToken cancellationToken)
    {
        await service.UpdateContactAsync(customerId, body.ToInput(), cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> AllowDebtAsync(long customerId, CustomerService service, CancellationToken cancellationToken)
    {
        await service.AllowDebtAsync(customerId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> DisallowDebtAsync(long customerId, CustomerService service, CancellationToken cancellationToken)
    {
        await service.DisallowDebtAsync(customerId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> DeactivateAsync(long customerId, CustomerService service, CancellationToken cancellationToken)
    {
        await service.DeactivateAsync(customerId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> ActivateAsync(long customerId, CustomerService service, CancellationToken cancellationToken)
    {
        await service.ActivateAsync(customerId, cancellationToken);
        return Results.NoContent();
    }

    /// <summary>Các ô của form khách. Thiếu tên thì coi như để trống: miền báo "Tên khách không được trống".</summary>
    internal sealed record CustomerBody(string? Name, string? Phone, string? LicensePlate)
    {
        public CustomerInput ToInput() => new(Name ?? "", Phone, LicensePlate);
    }
}
