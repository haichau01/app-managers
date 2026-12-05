using AppManagers.Shared.Abstractions;
using CarWash.Application.Abstractions;
using CarWash.Domain.Common;
using CarWash.Domain.Receivables;

namespace CarWash.Application.Receivables;

/// <summary>
/// Danh sách khách hàng (F40, M21 phần chưa có nợ). Cả hai vai trò thêm và sửa tên, số điện thoại, biển số;
/// cho phép nợ, ngừng dùng chỉ chủ tiệm (bảng 2.2, Api kiểm tra vai trò).
/// </summary>
public sealed class CustomerService(
    IUnitOfWork unitOfWork,
    ICarWashRowLocks carWashLocks,
    ICustomerRepository customers,
    ICustomerQueries customerQueries,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public Task<IReadOnlyList<CustomerSummary>> ListAsync(string? search, CancellationToken cancellationToken) =>
        customerQueries.ListAsync(CurrentBusinessLine, search, cancellationToken);

    public async Task<CustomerSummary> GetAsync(long customerId, CancellationToken cancellationToken) =>
        await customerQueries.FindAsync(customerId, cancellationToken) ?? throw CustomerErrors.NotFound();

    /// <returns>Id của khách mới.</returns>
    public Task<long> CreateAsync(CustomerInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Trùng số điện thoại chỉ cảnh báo ở React (M21), không chặn: hai người trong nhà dùng chung số
                var customer = Customer.Create(input.ToContact(), timeProvider.GetUtcNow());
                customers.Add(customer);

                // Lưu để có id ghi vào nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                auditLogger.Log(CustomerAudit.CreateAction, CustomerAudit.CustomersTable, customer.Id, null, AuditSnapshot.Of(customer));
                return customer.Id;
            },
            cancellationToken);

    public Task UpdateContactAsync(long customerId, CustomerInput input, CancellationToken cancellationToken) =>
        ChangeAsync(
            customerId,
            (customer, now) =>
            {
                customer.UpdateContact(input.ToContact(), now);
                return true;
            },
            cancellationToken);

    public Task AllowDebtAsync(long customerId, CancellationToken cancellationToken) =>
        ChangeAsync(customerId, (customer, now) => customer.AllowDebt(now), cancellationToken);

    public Task DisallowDebtAsync(long customerId, CancellationToken cancellationToken) =>
        ChangeAsync(customerId, (customer, now) => customer.DisallowDebt(now), cancellationToken);

    public Task DeactivateAsync(long customerId, CancellationToken cancellationToken) =>
        ChangeAsync(customerId, (customer, now) => customer.Deactivate(now), cancellationToken);

    public Task ActivateAsync(long customerId, CancellationToken cancellationToken) =>
        ChangeAsync(customerId, (customer, now) => customer.Activate(now), cancellationToken);

    private Task ChangeAsync(long customerId, Func<Customer, DateTimeOffset, bool> change, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Bậc 5: khoá khách, để không chạy đua với ghi nợ và thu nợ ở giai đoạn 3
                await carWashLocks.LockCustomerAsync(customerId, transactionToken);
                var customer = await customers.FindForChangeAsync(customerId, transactionToken) ?? throw CustomerErrors.NotFound();
                var before = AuditSnapshot.Of(customer);

                change(customer, timeProvider.GetUtcNow());

                // Bấm lại khi máy khác đã đổi trước: không có gì đổi thì không ghi nhật ký
                var after = AuditSnapshot.Of(customer);
                if (before != after)
                {
                    auditLogger.Log(CustomerAudit.UpdateAction, CustomerAudit.CustomersTable, customer.Id, before, after);
                }
            },
            cancellationToken);

    private sealed record AuditSnapshot(string Name, string? Phone, string? LicensePlate, bool CanOweDebt, bool IsActive)
    {
        public static AuditSnapshot Of(Customer customer) =>
            new(customer.Name, customer.Phone, customer.LicensePlate, customer.CanOweDebt, customer.IsActive);
    }
}
