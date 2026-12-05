using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

public interface IUserRepository
{
    Task<bool> AnyAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Khoá dòng người dùng đến hết transaction (bậc 7, FOR NO KEY UPDATE), để nhiều lần đăng nhập sai gửi cùng lúc
    /// được đếm lần lượt, không lần nào ghi đè lần khác.
    /// </summary>
    /// <param name="normalizedUsername">Đã qua <see cref="User.NormalizeUsername"/>.</param>
    Task<User?> FindByUsernameForUpdateAsync(string normalizedUsername, CancellationToken cancellationToken);

    /// <summary>Như <see cref="FindByUsernameForUpdateAsync"/>, tìm theo id.</summary>
    Task<User?> FindByIdForUpdateAsync(long userId, CancellationToken cancellationToken);

    void Add(User user);
}
