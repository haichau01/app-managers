using AppManagers.Shared.Auth;
using CarWash.Application.Cashbook;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Cashbook;

/// <summary>Quỹ, tài khoản nhận tiền và số dư (M12, M13; F17, F25, F28): chỉ chủ tiệm (bảng 2.2).</summary>
internal static class FundEndpoints
{
    public static IEndpointRouteBuilder MapFundEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var funds = endpoints.MapGroup("/funds").RequireAuthorization(AuthorizationPolicies.Owner);

        funds.MapGet("", ListAsync);
        funds.MapGet("/balances", GetBalancesAsync);
        funds.MapPost("", CreateAsync);
        funds.MapPut("/{fundId:long}", UpdateAsync);
        funds.MapPut("/{fundId:long}/opening", SetOpeningAsync);
        funds.MapPost("/{fundId:long}/set-default", SetDefaultAsync);
        funds.MapPost("/{fundId:long}/deactivate", DeactivateAsync);
        funds.MapPost("/{fundId:long}/activate", ActivateAsync);

        return endpoints;
    }

    private static Task<IReadOnlyList<FundSummary>> ListAsync(FundAdministrationService service, CancellationToken cancellationToken) =>
        service.ListAsync(cancellationToken);

    /// <param name="from">Ngày bắt đầu, dạng 2026-12-01, theo giờ Việt Nam.</param>
    /// <param name="to">Ngày kết thúc, gồm trọn ngày đó.</param>
    private static async Task<IResult> GetBalancesAsync(
        DateOnly? from,
        DateOnly? to,
        CashbookBalanceService service,
        CancellationToken cancellationToken)
    {
        if (from is not { } fromDate || to is not { } toDate)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["query"] = ["Cần ngày from, to."] });
        }

        return Results.Ok(await service.GetAsync(fromDate, toDate, cancellationToken));
    }

    private static async Task<IResult> SetOpeningAsync(
        long fundId,
        OpeningBody body,
        FundAdministrationService service,
        CancellationToken cancellationToken)
    {
        if (body.OpeningBalance is not { } openingBalance || body.StartDate is not { } startDate)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["body"] = ["Cần số dư ban đầu openingBalance và ngày bắt đầu startDate."],
            });
        }

        await service.SetOpeningAsync(fundId, openingBalance, startDate, cancellationToken);
        return Results.NoContent();
    }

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

    /// <summary>Số dư ban đầu (đồng, cho phép âm) và ngày bắt đầu của quỹ (M13).</summary>
    internal sealed record OpeningBody(long? OpeningBalance, DateOnly? StartDate);

    /// <summary>Thêm tài khoản kèm "Đặt làm mặc định"; thiếu thì không đặt.</summary>
    internal sealed record CreateBankAccountBody(string? Name, string? BankName, string? AccountNumber, bool IsDefault)
        : BankAccountBody(Name, BankName, AccountNumber);
}
