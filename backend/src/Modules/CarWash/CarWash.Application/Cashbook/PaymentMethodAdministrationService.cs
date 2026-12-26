using AppManagers.Shared.Abstractions;
using CarWash.Application.Abstractions;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;

namespace CarWash.Application.Cashbook;

/// <summary>Chủ tiệm quản lý hình thức thanh toán ở M20 (F16, F17).</summary>
public sealed class PaymentMethodAdministrationService(
    IUnitOfWork unitOfWork,
    CashbookSettingsLock settingsLock,
    ICarWashRowLocks carWashLocks,
    IPaymentMethodRepository paymentMethods,
    ICashbookQueries cashbookQueries,
    DefaultPaymentMethods defaultPaymentMethods,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    private static readonly BusinessLine CurrentBusinessLine = BusinessLine.CarWash;

    public async Task<IReadOnlyList<PaymentMethodSummary>> ListAsync(CancellationToken cancellationToken)
    {
        var methods = await cashbookQueries.ListPaymentMethodsAsync(cancellationToken);
        if (methods.Count > 0)
        {
            return methods;
        }

        await defaultPaymentMethods.EnsureAsync(cancellationToken);
        return await cashbookQueries.ListPaymentMethodsAsync(cancellationToken);
    }

    /// <returns>Id của hình thức mới.</returns>
    public Task<long> CreateAsync(PaymentMethodInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var settings = await settingsLock.LockAsync(CurrentBusinessLine, transactionToken);
                var method = settings.AddPaymentMethod(
                    input.Name,
                    PaymentMethodKinds.ToDomain(input.Kind),
                    input.DefaultFundId,
                    timeProvider.GetUtcNow());
                paymentMethods.Add(method);

                // Lưu để có id ghi vào nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                auditLogger.Log(
                    CashbookAudit.CreatePaymentMethodAction,
                    CashbookAudit.PaymentMethodsTable,
                    method.Id,
                    null,
                    AuditSnapshot.Of(method));
                return method.Id;
            },
            cancellationToken);

    public Task UpdateAsync(long paymentMethodId, PaymentMethodInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var settings = await settingsLock.LockAsync(CurrentBusinessLine, transactionToken);
                var method = settings.GetPaymentMethod(paymentMethodId);
                var before = AuditSnapshot.Of(method);

                // Chờ các lần thanh toán đang dùng hình thức này xong, để thấy khoản thu vừa ghi (M20)
                await carWashLocks.LockPaymentMethodForChangeAsync(paymentMethodId, transactionToken);
                var hasPayments = await cashbookQueries.PaymentMethodHasPaymentsAsync(paymentMethodId, transactionToken);

                settings.UpdatePaymentMethod(
                    paymentMethodId,
                    input.Name,
                    PaymentMethodKinds.ToDomain(input.Kind),
                    input.DefaultFundId,
                    hasPayments,
                    timeProvider.GetUtcNow());

                LogIfChanged(method.Id, before, AuditSnapshot.Of(method));
            },
            cancellationToken);

    public Task DeactivateAsync(long paymentMethodId, CancellationToken cancellationToken) =>
        ChangeAsync(paymentMethodId, (settings, now) => settings.DeactivatePaymentMethod(paymentMethodId, now), cancellationToken);

    public Task ActivateAsync(long paymentMethodId, CancellationToken cancellationToken) =>
        ChangeAsync(paymentMethodId, (settings, now) => settings.ActivatePaymentMethod(paymentMethodId, now), cancellationToken);

    private Task ChangeAsync(long paymentMethodId, Func<CashbookSettings, DateTimeOffset, bool> change, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var settings = await settingsLock.LockAsync(CurrentBusinessLine, transactionToken);
                var method = settings.GetPaymentMethod(paymentMethodId);
                var before = AuditSnapshot.Of(method);

                change(settings, timeProvider.GetUtcNow());

                LogIfChanged(method.Id, before, AuditSnapshot.Of(method));
            },
            cancellationToken);

    // Bấm lại khi máy khác đã đổi trước: không có gì đổi thì không ghi nhật ký
    private void LogIfChanged(long paymentMethodId, AuditSnapshot before, AuditSnapshot after)
    {
        if (before != after)
        {
            auditLogger.Log(CashbookAudit.UpdatePaymentMethodAction, CashbookAudit.PaymentMethodsTable, paymentMethodId, before, after);
        }
    }

    private sealed record AuditSnapshot(string Name, string Kind, long? DefaultFundId, bool IsActive)
    {
        public static AuditSnapshot Of(PaymentMethod method) =>
            new(method.Name, PaymentMethodKinds.From(method.Kind), method.DefaultFundId, method.IsActive);
    }
}
