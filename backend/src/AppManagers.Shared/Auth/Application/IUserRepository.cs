using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

public interface IUserRepository
{
    Task<bool> AnyAsync(CancellationToken cancellationToken);

    Task<bool> AnyWithRoleAsync(UserRole role, CancellationToken cancellationToken);

    /// <summary>
    /// Khoá dòng người dùng đến hết transaction (bậc 7, FOR NO KEY UPDATE), để nhiều lần đăng nhập sai gửi cùng lúc
    /// được đếm lần lượt, không lần nào ghi đè lần khác.
    /// </summary>
    /// <param name="normalizedUsername">Đã qua <see cref="User.NormalizeUsername"/>.</param>
    Task<User?> FindByUsernameForUpdateAsync(string normalizedUsername, CancellationToken cancellationToken);

    /// <summary>Như <see cref="FindByUsernameForUpdateAsync"/>, tìm theo id.</summary>
    Task<User?> FindByIdForUpdateAsync(long userId, CancellationToken cancellationToken);

    /// <summary>
    /// Khoá dòng người thao tác, người bị tác động cùng mọi chủ tiệm đang hoạt động, theo id (bậc 7), rồi mới đếm
    /// chủ tiệm còn lại (M20). Hai chủ tiệm khoá nhau cùng lúc: lần sau chờ lần trước xong, đọc lại thấy chỉ còn một người.
    /// Người thao tác có thể là cấp cao nhất, không nằm trong số chủ tiệm, nên phải khoá riêng.
    /// </summary>
    Task<IReadOnlyList<User>> FindForAdministrationAsync(long actorUserId, long userId, CancellationToken cancellationToken);

    /// <param name="normalizedUsername">Đã qua <see cref="User.NormalizeUsername"/>.</param>
    Task<bool> UsernameExistsAsync(string normalizedUsername, CancellationToken cancellationToken);

    /// <summary>Danh sách M20, theo thứ tự tạo.</summary>
    Task<IReadOnlyList<UserSummary>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Tài khoản xoá sau <paramref name="deletedAfter"/>, mới xoá trước (F54).</summary>
    Task<IReadOnlyList<DeletedUser>> ListDeletedAsync(DateTimeOffset deletedAfter, CancellationToken cancellationToken);

    /// <summary>Xoá tên đăng nhập, mật khẩu, việc giao khu của tài khoản xoá từ lúc này về trước; giữ họ tên cho đơn, phiếu cũ.</summary>
    Task PurgeDeletedAsync(DateTimeOffset deletedUntil, CancellationToken cancellationToken);

    void Add(User user);
}
