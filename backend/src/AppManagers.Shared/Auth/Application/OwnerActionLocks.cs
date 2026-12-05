using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

/// <summary>Khoá dòng trước khi chủ tiệm tác động lên một người dùng (sửa, khoá, mở khoá, đặt lại mật khẩu).</summary>
internal static class OwnerActionLocks
{
    /// <summary>
    /// Khoá người bị tác động cùng mọi chủ tiệm đang hoạt động (bậc 7), rồi kiểm tra lại người thao tác vẫn là một trong số đó.
    /// Quyền đã kiểm tra lúc yêu cầu đến, nhưng người thao tác có thể vừa bị khoá hay hạ vai trò trong lúc yêu cầu này chờ khoá dòng:
    /// khi đó không được làm tiếp, kẻo người vừa bị khoá đặt lại được mật khẩu của chủ tiệm khác.
    /// </summary>
    public static async Task<(User User, int ActiveOwnerCount)> LockAsync(
        IUserRepository users,
        long actorUserId,
        long userId,
        CancellationToken cancellationToken)
    {
        var lockedUsers = await users.FindWithActiveOwnersForUpdateAsync(userId, cancellationToken);
        if (!lockedUsers.Any(candidate => candidate.Id == actorUserId && candidate.IsActiveOwner))
        {
            throw UserErrors.NoLongerOwner();
        }

        var user = lockedUsers.SingleOrDefault(candidate => candidate.Id == userId) ?? throw UserErrors.UserNotFound();
        return (user, lockedUsers.Count(candidate => candidate.IsActiveOwner));
    }
}
