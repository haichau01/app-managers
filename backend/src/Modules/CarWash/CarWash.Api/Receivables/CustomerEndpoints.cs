using System.Security.Claims;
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
        customers.MapGet("/phone-matches", ListPhoneMatchesAsync);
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

    /// <param name="filter">ALL (mặc định) hoặc OWING (Đang nợ).</param>
    /// <param name="page">Trang, từ 1.</param>
    /// <param name="pageSize">Số dòng mỗi trang, mặc định 50; máy tính gửi số dòng vừa một màn.</param>
    private static async Task<IResult> ListAsync(
        string? search,
        string? filter,
        int? page,
        int? pageSize,
        ClaimsPrincipal user,
        CustomerService service,
        CancellationToken cancellationToken)
    {
        var selectedFilter = filter ?? CustomerFilters.All;
        if (!CustomerFilters.IsKnown(selectedFilter) || !ListQuery.IsValidPage(page, pageSize) || !ListQuery.IsValidSearch(search))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["query"] = [$"Bộ lọc là ALL hoặc OWING; {ListQuery.PageRule}; từ khoá tối đa {ListQuery.MaxSearchLength} ký tự."] });
        }

        // M21: tổng nợ chỉ chủ tiệm thấy
        var list = user.IsInRole(AuthorizationPolicies.OwnerRole)
            ? await service.ListWithTotalDebtAsync(search, selectedFilter, ListQuery.PageOf(page, pageSize), cancellationToken)
            : await service.ListAsync(search, selectedFilter, ListQuery.PageOf(page, pageSize), cancellationToken);
        return Results.Ok(list);
    }

    /// <param name="phone">Số điện thoại đang nhập.</param>
    /// <param name="exceptCustomerId">Khách đang sửa, không tính là trùng.</param>
    private static Task<IReadOnlyList<PhoneMatch>> ListPhoneMatchesAsync(
        string? phone,
        long? exceptCustomerId,
        CustomerService service,
        CancellationToken cancellationToken) =>
        service.ListPhoneMatchesAsync(phone ?? "", exceptCustomerId, cancellationToken);

    // Bảng 2.2: thu ngân chỉ thấy mã, ngày, số còn nợ ở hoá đơn nợ ngày trước
    private static Task<CustomerDetail> GetAsync(long customerId, ClaimsPrincipal user, CustomerService service, CancellationToken cancellationToken) =>
        user.IsInRole(AuthorizationPolicies.OwnerRole)
            ? service.GetAsync(customerId, cancellationToken)
            : service.GetForCashierAsync(customerId, cancellationToken);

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
