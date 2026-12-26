using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

/// <summary>Khoá dòng trước khi người quản trị tác động lên một người dùng (sửa, khoá, mở khoá, đặt lại mật khẩu).</summary>
internal static class UserAdministrationLocks
{
    /// <summary>
    /// Khoá người thao tác, người bị tác động cùng mọi chủ tiệm đang hoạt động (bậc 7), rồi kiểm tra lại người thao tác
    /// còn quyền. Quyền đã kiểm tra lúc yêu cầu đến, nhưng người thao tác có thể vừa bị khoá hay hạ vai trò trong lúc yêu cầu
    /// này chờ khoá dòng: khi đó không được làm tiếp, kẻo người vừa bị khoá đặt lại được mật khẩu của chủ tiệm khác.
    /// </summary>
    public static async Task<(User User, UserRole ActorRole, int ActiveOwnerCount)> LockAsync(
        IUserRepository users,
        long actorUserId,
        long userId,
        CancellationToken cancellationToken)
    {
        var lockedUsers = await users.FindForAdministrationAsync(actorUserId, userId, cancellationToken);

        var actor = lockedUsers.SingleOrDefault(candidate => candidate.Id == actorUserId);
        if (actor is null || actor.Status != UserStatus.Active || !UserAdministrationScope.CanAdministerCarWash(actor.Role))
        {
            throw UserErrors.NoLongerOwner();
        }

        // Cấp cao nhất, quản lý khu không thuộc trang này: báo không có, không để lộ là có tài khoản (bảng 2.2)
        var user = lockedUsers.SingleOrDefault(candidate => candidate.Id == userId);
        if (user is null || !UserAdministrationScope.IsCarWashAccount(user.Role))
        {
            throw UserErrors.UserNotFound();
        }

        // Tự sửa họ tên của mình thì được
        if (user.Id != actorUserId && !UserAdministrationScope.CanAdminister(actor.Role, user.Role))
        {
            throw UserErrors.SuperAdminOnly();
        }

        return (user, actor.Role, lockedUsers.Count(candidate => candidate.IsActiveOwner));
    }
}
