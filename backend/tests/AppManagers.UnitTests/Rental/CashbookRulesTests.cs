using AppManagers.Shared.Common;
using Rental.Domain.Cashbook;

namespace AppManagers.UnitTests.Rental;

/// <summary>Quy tắc của phiếu quỹ khu (mục 17.9), không cần cơ sở dữ liệu.</summary>
public sealed class CashbookRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 3, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = VietnamClock.DateOf(Now);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(Fund.MaxAmount + 1)]
    public void AmountOutOfRangeIsRejected(long amount)
    {
        var error = Assert.Throws<BusinessRuleException>(() => FundEntry.CreateReceipt("KA-PT00001", Cash(), amount, "Thu thử", Origin(Now)));

        Assert.Equal(CashbookErrors.InvalidAmountCode, error.Code);
    }

    [Fact]
    public void FutureEntryIsRejected()
    {
        var error = Assert.Throws<BusinessRuleException>(
            () => FundEntry.CreateExpense("KA-PC00001", Cash(), 1, "Chi thử", Origin(Now + TimeSpan.FromSeconds(1))));

        Assert.Equal(CashbookErrors.InvalidTimeCode, error.Code);
    }

    [Fact]
    public void TransferIntoTheSameFundIsRejected()
    {
        var cash = Cash();

        var error = Assert.Throws<BusinessRuleException>(
            () => FundEntry.CreateTransfer("KA-CQ00001", cash, "KA-CQ00001", cash, 1, null, Origin(Now)));

        Assert.Equal(CashbookErrors.SameFundTransferCode, error.Code);
    }

    [Fact]
    public void CancellingNeedsAReason()
    {
        var entry = FundEntry.CreateReceipt("KA-PT00001", Cash(), 1, "Thu thử", Origin(Now));

        Assert.Throws<BusinessRuleException>(() => entry.Cancel(1, "  ", Now));

        Assert.Equal(FundEntryStatus.Active, entry.Status);
    }

    private static Fund Cash() => Fund.CreateCash(propertyId: 1, Today, Now);

    private static FundEntryOrigin Origin(DateTimeOffset occurredAt) => new(Guid.NewGuid().ToString(), CreatedById: 1, occurredAt, Now);
}
