namespace AppManagers.Shared.Abstractions;

/// <summary>
/// Khoá của phần chung, giữ đến hết transaction (mục 5 thiết kế source base). Khoá của module ở interface riêng của module.
/// </summary>
public interface IRowLocks
{
    /// <summary>
    /// Bậc 1 của thứ tự khoá: khoá mã chống trùng trước khi tìm bản đã ghi, để hai lần gửi cùng mã không cùng ghi.
    /// Phải gọi trong <see cref="IUnitOfWork.RunInTransactionAsync{TResult}"/>.
    /// </summary>
    /// <param name="scope">Loại mã, mỗi loại một tên cố định, ví dụ "car-wash.order" cho ClientOrderId.</param>
    /// <param name="key">Mã chống trùng app gửi lên.</param>
    Task LockIdempotencyKeyAsync(string scope, string key, CancellationToken cancellationToken);

    /// <summary>
    /// Bậc 1 của thứ tự khoá: khoá theo tên khi chưa có dòng nào để khoá, ví dụ cả cây danh mục, một tên đăng nhập sắp thêm.
    /// Việc nào lấy cùng tên thì chạy lần lượt. Phải gọi trong <see cref="IUnitOfWork.RunInTransactionAsync{TResult}"/>.
    /// </summary>
    /// <param name="scope">Loại khoá, mỗi loại một tên cố định, ví dụ "car-wash.categories".</param>
    /// <param name="name">Thứ bị khoá trong loại đó, ví dụ tên đăng nhập.</param>
    Task LockNamedAsync(string scope, string name, CancellationToken cancellationToken);
}
