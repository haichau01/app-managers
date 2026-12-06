using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using CarWash.Application.Abstractions;
using CarWash.Application.Common;
using CarWash.Domain.Common;
using CarWash.Domain.Receivables;

namespace CarWash.Application.Receivables;

/// <summary>
/// Khách hàng và công nợ (F40, F43 phần xem; M21). Cả hai vai trò thêm và sửa tên, số điện thoại, biển số;
/// cho phép nợ, ngừng dùng chỉ chủ tiệm (bảng 2.2, Api kiểm tra vai trò).
/// </summary>
public sealed class CustomerService(
    IUnitOfWork unitOfWork,
    ICarWashRowLocks carWashLocks,
    ICustomerRepository customers,
    ICustomerQueries customerQueries,
    IDebtReceiptRepository debtReceipts,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    /// <summary>Danh sách cho thu ngân: không có tổng nợ (M21).</summary>
    public Task<CustomerListPage> ListAsync(string? search, string filter, PageRequest page, CancellationToken cancellationToken) =>
        customerQueries.ListAsync(CurrentBusinessLine, search, filter, page, cancellationToken);

    /// <summary>Danh sách cho chủ tiệm, kèm tổng nợ mọi khách (M21).</summary>
    public async Task<CustomerListPage> ListWithTotalDebtAsync(string? search, string filter, PageRequest page, CancellationToken cancellationToken)
    {
        var list = await customerQueries.ListAsync(CurrentBusinessLine, search, filter, page, cancellationToken);
        return list with { TotalDebt = await customerQueries.TotalDebtAsync(CurrentBusinessLine, cancellationToken) };
    }

    /// <summary>M21: số điện thoại trùng chỉ cảnh báo, không chặn (hai người trong nhà dùng chung số).</summary>
    public async Task<IReadOnlyList<PhoneMatch>> ListPhoneMatchesAsync(string phone, long? exceptCustomerId, CancellationToken cancellationToken) =>
        ContactRules.OptionalPhone(phone) is { } normalized
            ? await customerQueries.ListPhoneMatchesAsync(CurrentBusinessLine, normalized, exceptCustomerId, cancellationToken)
            : [];

    /// <summary>Chi tiết cho chủ tiệm: đủ số của mọi hoá đơn còn nợ.</summary>
    public async Task<CustomerDetail> GetAsync(long customerId, CancellationToken cancellationToken) =>
        await customerQueries.FindAsync(customerId, cancellationToken) ?? throw CustomerErrors.NotFound();

    /// <summary>
    /// Chi tiết cho thu ngân: hoá đơn nợ ngày trước chỉ có mã, ngày, số còn nợ (bảng 2.2), vì thu ngân không xem hoá đơn các ngày khác.
    /// </summary>
    public async Task<CustomerDetail> GetForCashierAsync(long customerId, CancellationToken cancellationToken)
    {
        var detail = await GetAsync(customerId, cancellationToken);
        var today = VietnamClock.DateOf(timeProvider.GetUtcNow());
        return detail with
        {
            OwedInvoices = [.. detail.OwedInvoices.Select(invoice => VietnamClock.DateOf(invoice.CompletedAt) == today
                ? invoice
                : invoice with { AmountDue = null, DebtAmount = null })],
        };
    }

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
            (customer, remainingDebt, now) =>
            {
                customer.UpdateContact(input.ToContact(), remainingDebt, now);
                return true;
            },
            cancellationToken);

    public Task AllowDebtAsync(long customerId, CancellationToken cancellationToken) =>
        ChangeAsync(customerId, (customer, _, now) => customer.AllowDebt(now), cancellationToken);

    public Task DisallowDebtAsync(long customerId, CancellationToken cancellationToken) =>
        ChangeAsync(customerId, (customer, _, now) => customer.DisallowDebt(now), cancellationToken);

    public Task DeactivateAsync(long customerId, CancellationToken cancellationToken) =>
        ChangeAsync(customerId, (customer, remainingDebt, now) => customer.Deactivate(remainingDebt, now), cancellationToken);

    public Task ActivateAsync(long customerId, CancellationToken cancellationToken) =>
        ChangeAsync(customerId, (customer, _, now) => customer.Activate(now), cancellationToken);

    private Task ChangeAsync(long customerId, Func<Customer, long, DateTimeOffset, bool> change, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Bậc 5: khoá khách rồi mới đọc nợ; ghi nợ khi thanh toán cũng khoá khách, nên nợ không tăng giữa chừng
                await carWashLocks.LockCustomerAsync(customerId, transactionToken);
                var customer = await customers.FindForChangeAsync(customerId, transactionToken) ?? throw CustomerErrors.NotFound();
                var remainingDebt = await debtReceipts.RemainingDebtAsync(customer.Id, transactionToken);
                var before = AuditSnapshot.Of(customer);

                change(customer, remainingDebt, timeProvider.GetUtcNow());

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
