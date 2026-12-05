using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using AppManagers.Shared.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace AppManagers.Infrastructure.Persistence;

internal sealed class RowLocks(AppDbContext dbContext) : IRowLocks
{
    // Đơn mới chưa có dòng để khoá nên khoá theo mã (mục 5 thiết kế source base, bậc 1)
    public Task LockIdempotencyKeyAsync(string scope, string key, CancellationToken cancellationToken) =>
        LockAsync(scope, key, cancellationToken);

    public Task LockNamedAsync(string scope, string name, CancellationToken cancellationToken) =>
        LockAsync(scope, name, cancellationToken);

    private async Task LockAsync(string scope, string key, CancellationToken cancellationToken)
    {
        // Khoá advisory dạng xact tự mở khi transaction kết thúc; ngoài transaction thì mở ngay, không chặn được gì
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Khoá phải nằm trong RunInTransactionAsync.");
        }

        await dbContext.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock({ToLockNumber(scope)}, {ToLockNumber(key)})",
            cancellationToken);
    }

    /// <summary>
    /// 4 byte đầu của SHA-256: ổn định giữa các lần chạy và các bản .NET, không như string.GetHashCode.
    /// Hai mã khác nhau trùng số thì chỉ phải chờ nhau, không ghi sai.
    /// </summary>
    private static int ToLockNumber(string text) =>
        BinaryPrimitives.ReadInt32BigEndian(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
