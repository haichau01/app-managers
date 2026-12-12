using Microsoft.AspNetCore.Authorization;
using Rental.Application.Access;

namespace Rental.Api.Access;

/// <summary>Cấp cao nhất, hoặc người được giao khu (mục 17.2, D22). Không hỏi vai trò trong phiên, tra dòng giao khu mỗi yêu cầu.</summary>
internal sealed class RentalUsersRequirement : IAuthorizationRequirement;

internal sealed class RentalUsersHandler(RentalAccess access) : AuthorizationHandler<RentalUsersRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, RentalUsersRequirement requirement)
    {
        // Chưa đăng nhập thì không có ai để tra; chính sách đã đòi đăng nhập nên trả 401
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        if (await access.FindRentalUserAsync(CancellationToken.None) is not null)
        {
            context.Succeed(requirement);
        }
    }
}
