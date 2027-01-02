using System.Globalization;
using System.Security.Claims;
using System.Text;
using AppManagers.Shared.Auth;
using AppManagers.Shared.Auth.Application;
using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Host.Auth;

/// <summary>Quản lý tài khoản của tiệm (F37, M20): chủ tiệm và cấp cao nhất (bảng 2.2).</summary>
internal static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var users = endpoints.MapGroup("/api/users").RequireAuthorization(AuthorizationPolicies.Owner);

        users.MapGet("", ListAsync);
        users.MapPost("", CreateAsync);
        users.MapPut("/{userId:long}", UpdateAsync);
        users.MapPost("/{userId:long}/lock", LockAsync);
        users.MapPost("/{userId:long}/unlock", UnlockAsync);
        users.MapPost("/{userId:long}/reset-password", ResetPasswordAsync);

        // F54: xoá, khôi phục tài khoản của tiệm và quản lý khu chỉ cấp cao nhất và quản trị
        users.MapGet("/trash", ListTrashAsync).RequireAuthorization(AuthorizationPolicies.SuperAdmin);
        users.MapDelete("/{userId:long}", DeleteAsync).RequireAuthorization(AuthorizationPolicies.SuperAdmin);
        users.MapPost("/{userId:long}/restore", RestoreAsync).RequireAuthorization(AuthorizationPolicies.SuperAdmin);

        return endpoints;
    }

    private static Task<IReadOnlyList<DeletedUser>> ListTrashAsync(UserTrashService service, CancellationToken cancellationToken) =>
        service.ListAsync(cancellationToken);

    /// <param name="confirmedName">Tên đăng nhập gõ lại để chắc là xoá đúng người.</param>
    private static async Task<IResult> DeleteAsync(
        long userId, string? confirmedName, ClaimsPrincipal user, UserTrashService service, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(SessionClaims.ReadUserId(user), userId, confirmedName, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> RestoreAsync(long userId, UserTrashService service, CancellationToken cancellationToken)
    {
        await service.RestoreAsync(userId, cancellationToken);
        return Results.NoContent();
    }

    private static Task<IReadOnlyList<UserSummary>> ListAsync(UserAdministrationService service, CancellationToken cancellationToken) =>
        service.ListAsync(cancellationToken);

    private static async Task<IResult> CreateAsync(
        CreateUserBody body,
        ClaimsPrincipal user,
        UserAdministrationService service,
        CancellationToken cancellationToken)
    {
        if (body.Role is not { } role)
        {
            return MissingRole();
        }

        // Thiếu trường chữ thì coi như để trống: miền báo đúng lỗi của ô đó
        var request = new CreateUserRequest(body.Username ?? "", body.LastName, body.FirstName ?? "", body.Password ?? "", role);
        var userId = await service.CreateAsync(SessionClaims.ReadRole(user), request, cancellationToken);
        return Results.Created($"/api/users/{userId}", new CreatedUserResponse(userId));
    }

    private static async Task<IResult> UpdateAsync(
        long userId,
        UpdateUserBody body,
        ClaimsPrincipal user,
        UserAdministrationService service,
        CancellationToken cancellationToken)
    {
        if (body.Role is not { } role)
        {
            return MissingRole();
        }

        await service.UpdateAsync(SessionClaims.ReadUserId(user), userId, new UpdateUserRequest(body.LastName, body.FirstName ?? "", role), cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> LockAsync(long userId, ClaimsPrincipal user, UserAdministrationService service, CancellationToken cancellationToken)
    {
        await service.LockAsync(SessionClaims.ReadUserId(user), userId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> UnlockAsync(long userId, ClaimsPrincipal user, UserAdministrationService service, CancellationToken cancellationToken)
    {
        await service.UnlockAsync(SessionClaims.ReadUserId(user), userId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> ResetPasswordAsync(
        long userId,
        ResetPasswordBody body,
        ClaimsPrincipal user,
        PasswordService service,
        CancellationToken cancellationToken)
    {
        // T30: React so hai ô mật khẩu; máy chủ chỉ nhận một
        await service.ResetUserPasswordAsync(SessionClaims.ReadUserId(user), userId, body.NewPassword ?? "", cancellationToken);
        return Results.NoContent();
    }

    // Không có vai trò mặc định: lỡ thiếu trường thì không được thành chủ tiệm
    private static IResult MissingRole() =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["role"] = ["Chọn vai trò."] });

    internal sealed record CreateUserBody(string? Username, string? LastName, string? FirstName, string? Password, UserRole? Role)
    {
        // Record tự in mọi thuộc tính khi ToString; lỡ ghi body vào log thì không lộ mật khẩu (mục 11.3)
        private bool PrintMembers(StringBuilder builder)
        {
            builder.Append(CultureInfo.InvariantCulture, $"Username = {Username}, LastName = {LastName}, FirstName = {FirstName}, Password = ***, Role = {Role}");
            return true;
        }
    }

    internal sealed record UpdateUserBody(string? LastName, string? FirstName, UserRole? Role);

    internal sealed record ResetPasswordBody(string? NewPassword)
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

    internal sealed record CreatedUserResponse(long Id);
}
