using AppManagers.Shared.Auth;
using CarWash.Application.Cashbook;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarWash.Api.Cashbook;

/// <summary>Hình thức thanh toán (M20; F16, F17): chỉ chủ tiệm (bảng 2.2).</summary>
internal static class PaymentMethodEndpoints
{
    public static IEndpointRouteBuilder MapPaymentMethodEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var methods = endpoints.MapGroup("/payment-methods").RequireAuthorization(AuthorizationPolicies.Owner);

        methods.MapGet("", ListAsync);
        methods.MapPost("", CreateAsync);
        methods.MapPut("/{paymentMethodId:long}", UpdateAsync);
        methods.MapPost("/{paymentMethodId:long}/deactivate", DeactivateAsync);
        methods.MapPost("/{paymentMethodId:long}/activate", ActivateAsync);

        return endpoints;
    }

    private static Task<IReadOnlyList<PaymentMethodSummary>> ListAsync(PaymentMethodAdministrationService service, CancellationToken cancellationToken) =>
        service.ListAsync(cancellationToken);

    private static async Task<IResult> CreateAsync(PaymentMethodBody body, PaymentMethodAdministrationService service, CancellationToken cancellationToken)
    {
        if (InvalidKind(body.Kind) is { } invalid)
        {
            return invalid;
        }

        var paymentMethodId = await service.CreateAsync(body.ToInput(), cancellationToken);
        return Results.Created($"/api/car-wash/payment-methods/{paymentMethodId}", new { Id = paymentMethodId });
    }

    private static async Task<IResult> UpdateAsync(
        long paymentMethodId,
        PaymentMethodBody body,
        PaymentMethodAdministrationService service,
        CancellationToken cancellationToken)
    {
        if (InvalidKind(body.Kind) is { } invalid)
        {
            return invalid;
        }

        await service.UpdateAsync(paymentMethodId, body.ToInput(), cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> DeactivateAsync(long paymentMethodId, PaymentMethodAdministrationService service, CancellationToken cancellationToken)
    {
        await service.DeactivateAsync(paymentMethodId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> ActivateAsync(long paymentMethodId, PaymentMethodAdministrationService service, CancellationToken cancellationToken)
    {
        await service.ActivateAsync(paymentMethodId, cancellationToken);
        return Results.NoContent();
    }

    // Loại không có mặc định: form luôn gửi, thiếu hoặc lạ là lỗi phía app
    private static IResult? InvalidKind(string? kind) =>
        kind is not null && PaymentMethodKinds.IsKnown(kind)
            ? null
            : Results.ValidationProblem(new Dictionary<string, string[]> { ["kind"] = ["Chọn loại Tiền mặt hoặc Chuyển khoản."] });

    /// <summary>Các ô của form. Tài khoản trống: chuyển khoản vào tài khoản mặc định lúc thu (mục 9.3).</summary>
    internal sealed record PaymentMethodBody(string? Name, string? Kind, long? DefaultFundId)
    {
        // Chỉ gọi sau InvalidKind
        public PaymentMethodInput ToInput() => new(Name ?? "", Kind!, DefaultFundId);
    }
}
