namespace AppManagers.Shared.Abstractions;

/// <summary>
/// Một việc ghi là một transaction: hoá đơn, phiếu thu, số nợ, trừ kho cùng lưu hoặc cùng không lưu (mục 5 thiết kế source base).
/// Chỉ use case ngoài cùng gọi <see cref="RunInTransactionAsync{TResult}"/>.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Mở transaction, chạy việc, lưu lần cuối rồi commit. Việc ném lỗi thì không lưu gì.
    /// Gặp deadlock thì chạy lại cả việc từ đầu, nên việc phải khoá và nạp lại dữ liệu bên trong <paramref name="work"/>.
    /// </summary>
    Task<TResult> RunInTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> work, CancellationToken cancellationToken);

    /// <summary>Lưu giữa chừng để lấy id (giao dịch quỹ, biến động kho, nhật ký). Chưa commit.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
