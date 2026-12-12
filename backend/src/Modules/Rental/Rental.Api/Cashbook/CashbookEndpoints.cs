using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Rental.Application.Cashbook;

namespace Rental.Api.Cashbook;

/// <summary>Sổ quỹ của một khu (PF17, PF22; PM12, PM16). Quyền theo khu do use case kiểm tra, như PropertyEndpoints.</summary>
internal static class CashbookEndpoints
{
    public static IEndpointRouteBuilder MapCashbookEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var property = endpoints.MapGroup("/properties/{propertyId:long}");

        property.MapGet("/funds", ListFundsAsync);
        property.MapPost("/funds", CreateBankAccountAsync);
        property.MapPut("/funds/{fundId:long}", UpdateFundAsync);

        property.MapGet("/fund-entries", ListEntriesAsync);
        property.MapPost("/fund-entries", CreateEntryAsync);
        property.MapGet("/fund-entries/{fundEntryId:long}", GetEntryAsync);
        property.MapPost("/fund-entries/{fundEntryId:long}/cancel", CancelEntryAsync);

        return endpoints;
    }

    private static Task<IReadOnlyList<FundView>> ListFundsAsync(long propertyId, FundService service, CancellationToken cancellationToken) =>
        service.ListAsync(propertyId, cancellationToken);

    private static async Task<IResult> CreateBankAccountAsync(
        long propertyId, FundInput body, FundService service, CancellationToken cancellationToken)
    {
        var fundId = await service.CreateBankAccountAsync(propertyId, body, cancellationToken);
        return Results.Created($"/api/rental/properties/{propertyId}/funds", new CreatedResponse(fundId));
    }

    private static async Task<IResult> UpdateFundAsync(
        long propertyId, long fundId, UpdateFundBody body, FundService service, CancellationToken cancellationToken)
    {
        // Thiếu isActive thì giữ là đang dùng: không lỡ ngừng một tài khoản vì app gửi thiếu trường
        var input = new FundInput(body.Name, body.BankName, body.AccountNumber, body.OpeningBalance, body.StartDate);
        await service.UpdateAsync(propertyId, fundId, input, body.IsActive ?? true, cancellationToken);
        return Results.NoContent();
    }

    /// <param name="filter">from, to dạng 2026-12-05 theo giờ Việt Nam, gồm trọn ngày to; fundId, kind, page, pageSize.</param>
    private static Task<FundEntryPage> ListEntriesAsync(
        long propertyId, [AsParameters] FundEntryFilter filter, FundEntryService service, CancellationToken cancellationToken) =>
        service.ListAsync(propertyId, filter, cancellationToken);

    private static Task<FundEntryReference> CreateEntryAsync(
        long propertyId, FundEntryInput body, FundEntryService service, CancellationToken cancellationToken) =>
        service.CreateAsync(propertyId, body, cancellationToken);

    private static Task<FundEntryDetail> GetEntryAsync(
        long propertyId, long fundEntryId, FundEntryService service, CancellationToken cancellationToken) =>
        service.GetAsync(propertyId, fundEntryId, cancellationToken);

    private static async Task<IResult> CancelEntryAsync(
        long propertyId, long fundEntryId, CancelFundEntryBody body, FundEntryService service, CancellationToken cancellationToken)
    {
        await service.CancelAsync(propertyId, fundEntryId, body.Reason, cancellationToken);
        return Results.NoContent();
    }

    internal sealed record UpdateFundBody(
        string? Name, string? BankName, string? AccountNumber, long? OpeningBalance, DateOnly? StartDate, bool? IsActive);

    internal sealed record CancelFundEntryBody(string? Reason);
}
