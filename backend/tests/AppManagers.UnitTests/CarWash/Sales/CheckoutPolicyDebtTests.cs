using AppManagers.Shared.Common;
using CarWash.Domain.Receivables;
using CarWash.Domain.Sales;

namespace AppManagers.UnitTests.CarWash.Sales;

/// <summary>Mục 4.3 bước 6, mục 4.8: ai được ghi nợ cho khách nào.</summary>
public sealed class CheckoutPolicyDebtTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 3, 0, 0, TimeSpan.Zero);

    private static Customer Debtor(bool canOweDebt = false, string? phone = "0909111222")
    {
        var customer = Customer.Create(CustomerContact.Create("Anh Ba", phone, null), Now);
        if (canOweDebt)
        {
            customer.AllowDebt(Now);
        }

        return customer;
    }

    // NT17: thu ngân không ghi nợ cho khách chưa bật "Cho phép nợ"
    [Fact]
    public void CashierCannotRecordDebtForACustomerNotAllowedToOwe()
    {
        var error = Assert.Throws<BusinessRuleException>(() => CheckoutPolicy.EnsureMayOweDebt(Debtor(), collectorIsOwner: false));

        Assert.Equal(SalesErrors.DebtNotAllowedCode, error.Code);
        Assert.Equal(BusinessRuleKind.Forbidden, error.Kind);
    }

    [Fact]
    public void CashierCanRecordDebtForACustomerAllowedToOwe() =>
        CheckoutPolicy.EnsureMayOweDebt(Debtor(canOweDebt: true), collectorIsOwner: false);

    // Mục 4.8: chủ tiệm ghi nợ được cho khách chưa bật "Cho phép nợ"
    [Fact]
    public void OwnerCanRecordDebtForAnyCustomer() =>
        CheckoutPolicy.EnsureMayOweDebt(Debtor(), collectorIsOwner: true);

    // Mục 4.8: khách nợ phải có số điện thoại hoặc biển số
    [Fact]
    public void DebtorWithoutPhoneOrPlateIsRejectedEvenForTheOwner()
    {
        var error = Assert.Throws<BusinessRuleException>(() => CheckoutPolicy.EnsureMayOweDebt(Debtor(phone: null), collectorIsOwner: true));

        Assert.Equal(CustomerErrors.DebtorNotIdentifiableCode, error.Code);
    }

    [Fact]
    public void InactiveCustomerCannotOwe()
    {
        var debtor = Debtor(canOweDebt: true);
        debtor.Deactivate(remainingDebt: 0, Now);

        var error = Assert.Throws<BusinessRuleException>(() => CheckoutPolicy.EnsureMayOweDebt(debtor, collectorIsOwner: true));

        Assert.Equal(SalesErrors.DebtorInactiveCode, error.Code);
    }
}
