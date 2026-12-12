using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Rental.Application.Administration;

namespace Rental.Api.Administration;

/// <summary>Tài khoản quản lý khu, giao khu cho chủ tiệm (PM14, PF21): chỉ cấp cao nhất.</summary>
internal static class PropertyManagerEndpoints
{
    public static IEndpointRouteBuilder MapPropertyManagerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/managers", ListAsync);
        endpoints.MapPost("/managers", CreateAsync);
        endpoints.MapPut("/managers/{userId:long}", UpdateAsync);
        endpoints.MapPost("/managers/{userId:long}/lock", LockAsync);
        endpoints.MapPost("/managers/{userId:long}/unlock", UnlockAsync);
        endpoints.MapPost("/managers/{userId:long}/reset-password", ResetPasswordAsync);

        endpoints.MapGet("/assignable-owners", ListAssignableOwnersAsync);
        endpoints.MapPut("/owners/{userId:long}/property", AssignOwnerAsync);
        endpoints.MapDelete("/owners/{userId:long}/property", UnassignOwnerAsync);
        return endpoints;
    }

    private static Task<IReadOnlyList<PropertyManagerSummary>> ListAsync(
        PropertyManagerAdministrationService service, CancellationToken cancellationToken) =>
        service.ListAsync(cancellationToken);

    private static async Task<IResult> CreateAsync(
        CreateManagerBody body, PropertyManagerAdministrationService service, CancellationToken cancellationToken)
    {
        if (body.PropertyId is not { } propertyId)
        {
            return MissingProperty();
        }

        // Thiếu trường chữ thì coi như để trống: miền báo đúng lỗi của ô đó
        var request = new CreatePropertyManagerRequest(propertyId, body.Username ?? "", body.LastName, body.FirstName ?? "", body.Password ?? "");
        var userId = await service.CreateAsync(request, cancellationToken);
        return Results.Created($"/api/rental/admin/managers/{userId}", new CreatedResponse(userId));
    }

    private static async Task<IResult> UpdateAsync(
        long userId, UpdateManagerBody body, PropertyManagerAdministrationService service, CancellationToken cancellationToken)
    {
        if (body.PropertyId is not { } propertyId)
        {
            return MissingProperty();
        }

        await service.UpdateAsync(userId, new UpdatePropertyManagerRequest(propertyId, body.LastName, body.FirstName ?? ""), cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> LockAsync(long userId, PropertyManagerAdministrationService service, CancellationToken cancellationToken)
    {
        await service.LockAsync(userId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> UnlockAsync(long userId, PropertyManagerAdministrationService service, CancellationToken cancellationToken)
    {
        await service.UnlockAsync(userId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> ResetPasswordAsync(
        long userId, ResetManagerPasswordBody body, PropertyManagerAdministrationService service, CancellationToken cancellationToken)
    {
        await service.ResetPasswordAsync(userId, body.NewPassword ?? "", cancellationToken);
        return Results.NoContent();
    }

    private static Task<IReadOnlyList<AssignableOwner>> ListAssignableOwnersAsync(
        PropertyManagerAdministrationService service, CancellationToken cancellationToken) =>
        service.ListAssignableOwnersAsync(cancellationToken);

    private static async Task<IResult> AssignOwnerAsync(
        long userId, AssignOwnerBody body, PropertyManagerAdministrationService service, CancellationToken cancellationToken)
    {
        if (body.PropertyId is not { } propertyId)
        {
            return MissingProperty();
        }

        await service.AssignOwnerAsync(userId, propertyId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> UnassignOwnerAsync(
        long userId, PropertyManagerAdministrationService service, CancellationToken cancellationToken)
    {
        await service.UnassignOwnerAsync(userId, cancellationToken);
        return Results.NoContent();
    }

    private static IResult MissingProperty() =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["propertyId"] = ["Chọn nhà trọ."] });

    internal sealed record CreateManagerBody(long? PropertyId, string? Username, string? LastName, string? FirstName, string? Password)
    {
        // Record tự in mọi thuộc tính khi ToString; lỡ ghi body vào log thì không lộ mật khẩu (mục 11.3)
        private bool PrintMembers(StringBuilder builder)
        {
            builder.Append(
                CultureInfo.InvariantCulture,
                $"PropertyId = {PropertyId}, Username = {Username}, LastName = {LastName}, FirstName = {FirstName}, Password = ***");
            return true;
        }
    }

    internal sealed record UpdateManagerBody(long? PropertyId, string? LastName, string? FirstName);

    internal sealed record AssignOwnerBody(long? PropertyId);

    internal sealed record ResetManagerPasswordBody(string? NewPassword)
    {
        // C# yêu cầu PrintMembers của record là hàm thường, không được static
#pragma warning disable CA1822
        private bool PrintMembers(StringBuilder builder)
        {
            builder.Append("NewPassword = ***");
            return true;
        }
#pragma warning restore CA1822
    }
}
