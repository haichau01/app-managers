using AppManagers.Shared.Common;
using CarWash.Domain.Common;
using CarWash.Domain.Receivables;

namespace AppManagers.UnitTests.CarWash.Receivables;

public sealed class DebtReceiptTests
{
    private const string Key = "7f0c1d1e-2f6a-4f63-9d8e-3c2b1a0f9e8d";
    private const long CustomerId = 7;
    private const long MethodId = 10;
    private const long FundId = 2;
    private const long OlderOrderId = 100;
    private const long NewerOrderId = 101;

    private static readonly DateTimeOffset Now = new(2026, 12, 6, 3, 0, 0, TimeSpan.Zero);

    // Hoá đơn mới hơn đứng trước trong danh sách để chắc thứ tự trừ theo giờ hoàn tất, không theo thứ tự đọc
    private static readonly InvoiceDebt[] Debts =
    [
        new(NewerOrderId, Now - TimeSpan.FromDays(1), 500_000),
        new(OlderOrderId, Now - TimeSpan.FromDays(3), 1_000_000),
    ];

    private static DebtReceipt Collect(bool isCash, long received, AllocationMode mode = AllocationMode.OldestFirst, long? orderId = null) =>
        DebtReceipt.Collect("TN000001", CustomerId, MethodId, FundId, isCash, received, mode, orderId, Debts, Key, 5, Now);

    // Mục 4.8: trừ vào hoá đơn cũ nhất trước
    [Fact]
    public void OldestInvoiceIsPaidFirst()
    {
        var receipt = Collect(isCash: false, 1_200_000);

        Assert.Equal(
            [(OlderOrderId, 1_000_000L), (NewerOrderId, 200_000L)],
            receipt.Allocations.Select(allocation => (allocation.OrderId, allocation.Amount)));
        Assert.Equal(1_200_000, receipt.Amount);
    }

    // 6.5 quy tắc 3: tiền mặt khách đưa dư thì thối lại, chỉ ghi số thực giữ
    [Fact]
    public void CashAboveTheDebtGivesChange()
    {
        var receipt = Collect(isCash: true, 2_000_000);

        Assert.Equal(1_500_000, receipt.Amount);
        Assert.Equal(2_000_000, receipt.CashReceived);
        Assert.Equal(500_000, receipt.ChangeAmount);
    }

    // M22: chuyển khoản không vượt số nợ
    [Fact]
    public void TransferAboveTheDebtIsRejected()
    {
        var error = Assert.Throws<BusinessRuleException>(() => Collect(isCash: false, 1_500_001));

        Assert.Equal(DebtErrors.DebtExceededCode, error.Code);
        Assert.Equal(1_500_000L, error.Details[DebtErrors.RemainingDebtDetail]);
    }

    // M22: trừ vào một hoá đơn thì không đụng hoá đơn khác, và không vượt nợ của hoá đơn đó
    [Fact]
    public void SingleInvoiceTakesOnlyThatInvoice()
    {
        var receipt = Collect(isCash: false, 500_000, AllocationMode.SingleInvoice, NewerOrderId);

        Assert.Equal([(NewerOrderId, 500_000L)], receipt.Allocations.Select(allocation => (allocation.OrderId, allocation.Amount)));
    }

    [Fact]
    public void SingleInvoiceAboveItsDebtIsRejected()
    {
        var error = Assert.Throws<BusinessRuleException>(() => Collect(isCash: false, 600_000, AllocationMode.SingleInvoice, NewerOrderId));

        Assert.Equal(DebtErrors.DebtExceededCode, error.Code);
    }

    [Fact]
    public void CustomerWithoutDebtCannotPay()
    {
        var error = Assert.Throws<BusinessRuleException>(() =>
            DebtReceipt.Collect("TN000001", CustomerId, MethodId, FundId, isCash: true, 100_000, AllocationMode.OldestFirst, null, [], Key, 5, Now));

        Assert.Equal(DebtErrors.DebtExceededCode, error.Code);
    }

    // 6.5 quy tắc 4
    [Fact]
    public void ReceiptOnACancelledInvoiceCannotBeCancelled()
    {
        var receipt = Collect(isCash: false, 1_200_000);

        var error = Assert.Throws<BusinessRuleException>(() => receipt.Cancel(5, "Thu nhầm", [NewerOrderId], Now));

        Assert.Equal(DebtErrors.ReceiptOnCancelledInvoiceCode, error.Code);
    }

    [Fact]
    public void CancellingKeepsTheReceiptWithTheReason()
    {
        var receipt = Collect(isCash: false, 1_200_000);

        receipt.Cancel(5, " Thu nhầm ", [], Now);

        Assert.Equal(DocumentStatus.Cancelled, receipt.Status);
        Assert.Equal("Thu nhầm", receipt.CancelReason);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AmountMustBePositive(long received)
    {
        var error = Assert.Throws<BusinessRuleException>(() => Collect(isCash: true, received));

        Assert.Equal(DebtErrors.InvalidAmountCode, error.Code);
    }
}
