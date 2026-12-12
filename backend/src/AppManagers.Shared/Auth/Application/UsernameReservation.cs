using AppManagers.Shared.Abstractions;

namespace AppManagers.Shared.Auth.Application;

/// <summary>Giữ một tên đăng nhập đến hết transaction, dùng chung cho mọi nơi tạo tài khoản.</summary>
internal static class UsernameReservation
{
    private const string LockScope = "users.username";

    /// <summary>
    /// Hai lần thêm cùng một tên chạy lần lượt: lần sau thấy tên đã có và nhận câu báo rõ ràng thay vì lỗi ràng buộc.
    /// </summary>
    public static async Task ReserveAsync(
        IRowLocks rowLocks, IUserRepository users, string normalizedUsername, CancellationToken cancellationToken)
    {
        await rowLocks.LockNamedAsync(LockScope, normalizedUsername, cancellationToken);
        if (await users.UsernameExistsAsync(normalizedUsername, cancellationToken))
        {
            throw UserErrors.UsernameTaken();
        }
    }
}
