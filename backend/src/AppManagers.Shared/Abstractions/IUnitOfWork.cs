namespace AppManagers.Shared.Abstractions;

/// <summary>
/// Một việc ghi là một transaction: hoá đơn, phiếu thu, số nợ, trừ kho cùng lưu hoặc cùng không lưu.
/// Chỉ use case ngoài cùng gọi <see cref="RunInTransactionAsync{TResult}"/>.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Mở transaction, chạy việc, lưu lần cuối rồi commit. Việc ném lỗi thì không lưu gì.
    /// Gặp deadlock thì chạy lại cả việc từ đầu, nên việc phải khoá, nạp lại dữ liệu và tạo entity mới bên trong <paramref name="work"/>.
    /// Entity tạo bên ngoài đã có id từ lần chạy trước; thêm lại thì ghi trùng id.
    /// </summary>
    Task<TResult> RunInTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> work, CancellationToken cancellationToken);

    /// <summary>Như <see cref="RunInTransactionAsync{TResult}"/>, cho việc ghi không cần trả kết quả.</summary>
    Task RunInTransactionAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken);

    /// <summary>
    /// Làm thử rồi huỷ mọi thay đổi, để biết trước kết quả (bảng ảnh hưởng khi xoá, mục 4.12). Khoá và lỗi nghiệp vụ như khi làm thật.
    /// </summary>
    Task<TResult> RunAndRollBackAsync<TResult>(Func<CancellationToken, Task<TResult>> work, CancellationToken cancellationToken);

    /// <summary>Lưu giữa chừng để lấy id (giao dịch quỹ, biến động kho, nhật ký). Chưa commit; chỉ gọi bên trong <see cref="RunInTransactionAsync{TResult}"/>.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
