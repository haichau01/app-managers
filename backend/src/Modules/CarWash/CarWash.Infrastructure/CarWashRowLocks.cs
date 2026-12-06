using AppManagers.Infrastructure.Persistence;
using CarWash.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Infrastructure;

/// <summary>
/// Đơn khoá FOR UPDATE (16.2). Phiếu, khách, sản phẩm khoá FOR NO KEY UPDATE, để không chặn việc kiểm tra khoá ngoại
/// khi máy khác ghi dòng hàng hay nhật ký trỏ tới chúng (mục 5 thiết kế source base).
/// </summary>
internal sealed class CarWashRowLocks(AppDbContext dbContext) : ICarWashRowLocks
{
    public async Task LockOrderAsync(long orderId, CancellationToken cancellationToken)
    {
        EnsureInTransaction();
        await dbContext.Database
            .SqlQuery<long>($"SELECT id AS \"Value\" FROM orders WHERE id = {orderId} FOR UPDATE")
            .ToListAsync(cancellationToken);
    }

    public async Task LockOrdersAsync(IReadOnlyCollection<long> orderIds, CancellationToken cancellationToken)
    {
        EnsureInTransaction();
        if (orderIds.Count == 0)
        {
            return;
        }

        var ids = orderIds.Distinct().ToArray();

        // ORDER BY id để mọi việc khoá theo cùng thứ tự, tránh deadlock
        await dbContext.Database
            .SqlQuery<long>($"SELECT id AS \"Value\" FROM orders WHERE id = ANY({ids}) ORDER BY id FOR UPDATE")
            .ToListAsync(cancellationToken);
    }

    public async Task LockDebtReceiptAsync(long debtReceiptId, CancellationToken cancellationToken)
    {
        EnsureInTransaction();
        await dbContext.Database
            .SqlQuery<long>($"SELECT id AS \"Value\" FROM debt_receipts WHERE id = {debtReceiptId} FOR NO KEY UPDATE")
            .ToListAsync(cancellationToken);
    }

    public async Task LockStockDocumentAsync(long stockDocumentId, CancellationToken cancellationToken)
    {
        EnsureInTransaction();
        await dbContext.Database
            .SqlQuery<long>($"SELECT id AS \"Value\" FROM stock_documents WHERE id = {stockDocumentId} FOR NO KEY UPDATE")
            .ToListAsync(cancellationToken);
    }

    public async Task LockFundEntriesAsync(IReadOnlyCollection<long> fundEntryIds, CancellationToken cancellationToken)
    {
        EnsureInTransaction();
        var ids = fundEntryIds.Distinct().ToArray();
        await dbContext.Database
            .SqlQuery<long>($"SELECT id AS \"Value\" FROM fund_entries WHERE id = ANY({ids}) ORDER BY id FOR NO KEY UPDATE")
            .ToListAsync(cancellationToken);
    }

    public async Task LockCustomerAsync(long customerId, CancellationToken cancellationToken)
    {
        EnsureInTransaction();
        await dbContext.Database
            .SqlQuery<long>($"SELECT id AS \"Value\" FROM customers WHERE id = {customerId} FOR NO KEY UPDATE")
            .ToListAsync(cancellationToken);
    }

    public async Task LockProductsAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken)
    {
        EnsureInTransaction();
        if (productIds.Count == 0)
        {
            return;
        }

        var ids = productIds.Distinct().ToArray();

        // ORDER BY id để mọi việc khoá theo cùng thứ tự, tránh deadlock
        await dbContext.Database
            .SqlQuery<long>($"SELECT id AS \"Value\" FROM products WHERE id = ANY({ids}) ORDER BY id FOR NO KEY UPDATE")
            .ToListAsync(cancellationToken);
    }

    public async Task LockPaymentMethodsForUseAsync(IReadOnlyCollection<long> paymentMethodIds, CancellationToken cancellationToken)
    {
        EnsureInTransaction();
        if (paymentMethodIds.Count == 0)
        {
            return;
        }

        var ids = paymentMethodIds.Distinct().ToArray();

        // FOR KEY SHARE xung đột với FOR UPDATE của việc sửa hình thức, không xung đột giữa các lần thanh toán
        await dbContext.Database
            .SqlQuery<long>($"SELECT id AS \"Value\" FROM payment_methods WHERE id = ANY({ids}) ORDER BY id FOR KEY SHARE")
            .ToListAsync(cancellationToken);
    }

    public async Task LockPaymentMethodForChangeAsync(long paymentMethodId, CancellationToken cancellationToken)
    {
        EnsureInTransaction();
        await dbContext.Database
            .SqlQuery<long>($"SELECT id AS \"Value\" FROM payment_methods WHERE id = {paymentMethodId} FOR UPDATE")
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
