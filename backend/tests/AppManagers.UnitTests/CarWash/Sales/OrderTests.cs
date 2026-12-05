using AppManagers.Shared.Common;
using CarWash.Domain.Sales;

namespace AppManagers.UnitTests.CarWash.Sales;

public sealed class OrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 3, 0, 0, TimeSpan.Zero);

    private static readonly SoldProduct Package = new(1, "SP000001", "Trọn gói 7", "lần", 10, "Rửa xe", null, null, 30_000m);

    // Mục 4.1: chỉ DRAFT → COMPLETED, DRAFT → CANCELLED, COMPLETED → CANCELLED
    [Theory]
    [InlineData(OrderStatus.Draft, OrderStatus.Completed, true)]
    [InlineData(OrderStatus.Draft, OrderStatus.Cancelled, true)]
    [InlineData(OrderStatus.Completed, OrderStatus.Cancelled, true)]
    [InlineData(OrderStatus.Draft, OrderStatus.Draft, false)]
    [InlineData(OrderStatus.Completed, OrderStatus.Draft, false)]
    [InlineData(OrderStatus.Completed, OrderStatus.Completed, false)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Draft, false)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Completed, false)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Cancelled, false)]
    public void OnlyTransitionsOfSection41AreAllowed(OrderStatus from, OrderStatus to, bool allowed) =>
        Assert.Equal(allowed, Order.CanMove(from, to));

    [Fact]
    public void NewDraftStartsAtVersionOneWithZeroCost()
    {
        var order = Order.CreateDraft("DH000001", Guid.NewGuid().ToString(), Content(quantity: 1), createdById: 5, Now);

        Assert.Equal(OrderStatus.Draft, order.Status);
        Assert.Equal(1, order.Version);
        Assert.Equal(100_000, order.AmountDue);
        Assert.Equal(0, order.Lines[0].UnitCostPrice);
        Assert.Equal(0, order.Lines[0].CostAmount);
    }

    [Fact]
    public void SameContentIsRecognisedAndDifferentContentIsNot()
    {
        var order = Order.CreateDraft("DH000001", Guid.NewGuid().ToString(), Content(quantity: 1), createdById: 5, Now);

        Assert.True(order.HasSameContent(Content(quantity: 1)));
        Assert.False(order.HasSameContent(Content(quantity: 2)));
    }

    [Fact]
    public void ReplacingADraftReturnsOldLinesAndBumpsVersion()
    {
        var order = Order.CreateDraft("DH000001", Guid.NewGuid().ToString(), Content(quantity: 1), createdById: 5, Now);
        var oldLine = order.Lines[0];

        var removed = order.ReplaceDraft(Content(quantity: 2), Now);

        Assert.Equal([oldLine], removed);
        Assert.Equal(2, order.Version);
        Assert.Equal(200_000, order.AmountDue);
    }

    // M04: cần ít nhất 1 dòng để lưu
    [Fact]
    public void DraftWithoutLinesIsRejected()
    {
        var error = Assert.Throws<BusinessRuleException>(() =>
            Order.CreateDraft("DH000001", Guid.NewGuid().ToString(), new DraftContent(OrderContact.Empty, null, []), 5, Now));

        Assert.Equal(SalesErrors.OrderEmptyCode, error.Code);
    }

    // T38: giảm 0 coi như không giảm
    [Fact]
    public void ZeroLineDiscountIsStoredAsNoDiscount()
    {
        var line = DraftLine.Create(Package, allowsFractionalQuantity: false, 1, 100_000, LineDiscount.ByAmount(0), note: null);

        Assert.Null(line.Discount);
    }

    [Fact]
    public void CancelledDraftCannotBeCancelledAgain()
    {
        var order = Order.CreateDraft("DH000001", Guid.NewGuid().ToString(), Content(quantity: 1), createdById: 5, Now);
        order.CancelDraft(cancelledById: 5, reason: "  ", Now);

        Assert.Null(order.CancelReason);
        Assert.Throws<InvalidOperationException>(() => order.CancelDraft(5, null, Now));
    }

    private static DraftContent Content(decimal quantity) => new(
        OrderContact.Create("51a-000.00", null, null),
        null,
        [DraftLine.Create(Package, allowsFractionalQuantity: false, quantity, 100_000, discount: null, note: null)]);
}
