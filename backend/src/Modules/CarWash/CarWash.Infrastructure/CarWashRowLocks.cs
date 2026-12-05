using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure;

internal sealed class CarWashRowLocks(AppDbContext dbContext) : ICarWashRowLocks
{
    public async Task LockProductsAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken)
    {
        EnsureInTransaction();
        if (productIds.Count == 0)
        {
            return;
        }

        var ids = productIds.Distinct().ToArray();

        // FOR NO KEY UPDATE (mục 5 thiết kế source base): không chặn kiểm tra khoá ngoại khi máy khác ghi dòng đơn.
        // ORDER BY id để mọi việc khoá theo cùng thứ tự, tránh deadlock
        await dbContext.Database
            .SqlQuery<long>($"SELECT id AS \"Value\" FROM products WHERE id = ANY({ids}) ORDER BY id FOR NO KEY UPDATE")
            .ToListAsync(cancellationToken);
    }

    // Khoá dòng ngoài transaction mở ngay sau câu lệnh, không chặn được gì
    private void EnsureInTransaction()
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Khoá dòng phải nằm trong RunInTransactionAsync.");
        }
    }
}
