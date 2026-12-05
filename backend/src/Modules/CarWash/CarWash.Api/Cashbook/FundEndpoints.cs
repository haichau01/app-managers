using AppManagers.Shared.Auth;
using CarWash.Application.Cashbook;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Cashbook;

/// <summary>Quỹ và tài khoản nhận tiền (M13, phần form; F17): chỉ chủ tiệm (bảng 2.2).</summary>
internal static class FundEndpoints
{
    public static IEndpointRouteBuilder MapFundEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var funds = endpoints.MapGroup("/funds").RequireAuthorization(AuthorizationPolicies.Owner);

        funds.MapGet("", ListAsync);
        funds.MapPost("", CreateAsync);
        funds.MapPut("/{fundId:long}", UpdateAsync);
        funds.MapPost("/{fundId:long}/set-default", SetDefaultAsync);
        funds.MapPost("/{fundId:long}/deactivate", DeactivateAsync);
        funds.MapPost("/{fundId:long}/activate", ActivateAsync);

        return endpoints;
    }

    private static Task<IReadOnlyList<FundSummary>> ListAsync(FundAdministrationService service, CancellationToken cancellationToken) =>
        service.ListAsync(cancellationToken);

    private static async Task<IResult> CreateAsync(CreateBankAccountBody body, FundAdministrationService service, CancellationToken cancellationToken)
    {
        var fundId = await service.CreateBankAccountAsync(body.ToInput(), body.IsDefault, cancellationToken);
        return Results.Created($"/api/car-wash/funds/{fundId}", new { Id = fundId });
    }

    private static async Task<IResult> UpdateAsync(long fundId, BankAccountBody body, FundAdministrationService service, CancellationToken cancellationToken)
    {
        await service.UpdateBankAccountAsync(fundId, body.ToInput(), cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> SetDefaultAsync(long fundId, FundAdministrationService service, CancellationToken cancellationToken)
    {
        await service.SetDefaultAsync(fundId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> DeactivateAsync(long fundId, FundAdministrationService service, CancellationToken cancellationToken)
    {
        await service.DeactivateAsync(fundId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> ActivateAsync(long fundId, FundAdministrationService service, CancellationToken cancellationToken)
    {
        await service.ActivateAsync(fundId, cancellationToken);
        return Results.NoContent();
    }

    /// <summary>Các ô của form tài khoản. Thiếu tên thì coi như để trống: miền báo "Tên gợi nhớ không được trống".</summary>
    internal record BankAccountBody(string? Name, string? BankName, string? AccountNumber)
    {
        public BankAccountInput ToInput() => new(Name ?? "", BankName, AccountNumber);
    }

    /// <summary>Thêm tài khoản kèm "Đặt làm mặc định"; thiếu thì không đặt.</summary>
    internal sealed record CreateBankAccountBody(string? Name, string? BankName, string? AccountNumber, bool IsDefault)
        : BankAccountBody(Name, BankName, AccountNumber);
}
