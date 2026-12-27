using System.Reflection;
using AppManagers.Shared.Common;
using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;

namespace AppManagers.UnitTests.CarWash.Cashbook;

public sealed class ManualFundEntryTests
{
    private const string Key = "7f0c1d1e-2f6a-4f63-9d8e-3c2b1a0f9e8d";
    private const long UserId = 5;

    private static readonly DateTimeOffset Now = new(2026, 12, 6, 3, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly StartDate = new(2026, 12, 1);

    private static readonly Fund Cash = WithId(Fund.CreateCash("Tiền mặt", StartDate, Now), 1);
    private static readonly Fund Account = WithId(Fund.CreateCash("Tài khoản A", StartDate, Now), 2);

    // M14: số tiền là số nguyên lớn hơn 0
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(FundEntry.MaxManualAmount + 1)]
    public void AmountOutsideTheAllowedRangeIsRejected(long amount)
    {
        var error = Assert.Throws<BusinessRuleException>(() =>
            FundEntry.ManualPayment("PC000001", Cash, amount, null, "Tiền điện", Key, UserId, Now, Now));

        Assert.Equal(CashbookErrors.InvalidFundEntryAmountCode, error.Code);
    }

    // F52: ghi chú để trống thì nội dung là tên loại chi
    [Theory]
    [InlineData(null, "Tiền điện")]
    [InlineData("  ", "Tiền điện")]
    [InlineData(" Kỳ tháng 12 ", "Kỳ tháng 12")]
    public void PaymentWithoutNoteIsDescribedByItsExpenseType(string? note, string expectedDescription)
    {
        var entry = FundEntry.ManualPayment("PC000001", Cash, 300_000, ExpenseType.Create("Tiền điện", Now), note, Key, UserId, Now, Now);

        Assert.Equal(expectedDescription, entry.Description);
    }

    // F52: loại chi đã ngừng dùng không ghi thêm phiếu
    [Fact]
    public void PaymentWithAnInactiveExpenseTypeIsRejected()
    {
        var type = ExpenseType.Create("Tiền điện", Now);
        type.Deactivate(Now);

        var error = Assert.Throws<BusinessRuleException>(() =>
            FundEntry.ManualPayment("PC000001", Cash, 300_000, type, null, Key, UserId, Now, Now));

        Assert.Equal(CashbookErrors.ExpenseTypeInactiveCode, error.Code);
    }

    // M14: lý do 1–200 ký tự với phiếu thu, chi
    [Fact]
    public void ReceiptWithoutReasonIsRejected()
    {
        var error = Assert.Throws<BusinessRuleException>(() =>
            FundEntry.ManualReceipt("PT000001", Cash, 100_000, "  ", Key, UserId, Now, Now));

        Assert.Equal(NameRules.InvalidNameCode, error.Code);
    }

    // M14: thời gian không ở tương lai, không trước ngày bắt đầu của quỹ (6.1 quy tắc 16)
    [Fact]
    public void EntryBeforeTheFundStartDateIsRejected()
    {
        var lastMomentBefore = VietnamClock.StartOf(StartDate).AddTicks(-1);

        var error = Assert.Throws<BusinessRuleException>(() =>
            FundEntry.ManualPayment("PC000001", Cash, 100_000, null, "Tiền điện", Key, UserId, lastMomentBefore, Now));

        Assert.Equal(CashbookErrors.InvalidFundEntryTimeCode, error.Code);
    }

    [Fact]
    public void EntryInTheFutureIsRejected()
    {
        var error = Assert.Throws<BusinessRuleException>(() =>
            FundEntry.ManualPayment("PC000001", Cash, 100_000, null, "Tiền điện", Key, UserId, Now + TimeSpan.FromMinutes(1), Now));

        Assert.Equal(CashbookErrors.InvalidFundEntryTimeCode, error.Code);
    }

    [Fact]
    public void BackdatedEntryOnTheStartDateIsAccepted()
    {
        var startOfDay = VietnamClock.StartOf(StartDate);

        var entry = FundEntry.ManualPayment("PC000001", Cash, 300_000, null, " Tiền điện ", Key, UserId, startOfDay, Now);

        Assert.Equal(startOfDay, entry.OccurredAt);
        Assert.Equal("Tiền điện", entry.Description);
        Assert.Equal(FundEntryKind.OtherOut, entry.Kind);
        Assert.Equal(FundDirection.Out, entry.Direction);
    }

    // Mục 9.3: chuyển quỹ gồm 2 dòng cùng mã CQ, chi ở quỹ đi, thu ở quỹ đến; lý do không bắt buộc
    [Fact]
    public void TransferWritesTwoEntriesWithTheSameCode()
    {
        var entries = FundEntry.ManualTransfer("CQ000001", Cash, Account, 400_000, null, Key, UserId, Now, Now);

        Assert.Equal(
            [(Cash.Id, FundDirection.Out), (Account.Id, FundDirection.In)],
            entries.Select(entry => (entry.FundId, entry.Direction)));
        Assert.All(entries, entry => Assert.Equal("CQ000001", entry.Code));
        Assert.All(entries, entry => Assert.Equal(Key, entry.IdempotencyKey));
        Assert.All(entries, entry => Assert.Equal("Chuyển từ Tiền mặt sang Tài khoản A", entry.Description));
    }

    [Fact]
    public void TransferToTheSameFundIsRejected()
    {
        var error = Assert.Throws<BusinessRuleException>(() =>
            FundEntry.ManualTransfer("CQ000001", Cash, Cash, 400_000, null, Key, UserId, Now, Now));

        Assert.Equal(CashbookErrors.SameFundTransferCode, error.Code);
    }

    // T43: không tạo phiếu vào quỹ đã ngừng dùng
    [Fact]
    public void EntryIntoAnInactiveFundIsRejected()
    {
        List<Fund> funds = [WithId(Fund.CreateCash("Tiền mặt", StartDate, Now), 1)];
        var settings = new CashbookSettings(funds, []);
        var inactive = WithId(settings.AddBankAccount(BankAccountDetails.Create("Tài khoản cũ", null, null), StartDate, Now), 3);
        funds.Add(inactive);
        settings.DeactivateAccount(inactive.Id, Now);

        var error = Assert.Throws<BusinessRuleException>(() =>
            FundEntry.ManualTransfer("CQ000001", Cash, inactive, 400_000, null, Key, UserId, Now, Now));

        Assert.Equal(CashbookErrors.FundInactiveCode, error.Code);
    }

    // F27: huỷ phiếu kèm lý do, giữ lại phiếu
    [Fact]
    public void CancellingKeepsTheEntryWithTheReason()
    {
        var entry = FundEntry.ManualReceipt("PT000001", Cash, 100_000, "Thu khác", Key, UserId, Now, Now);

        entry.Cancel(UserId, " Ghi nhầm ", Now);

        Assert.Equal(DocumentStatus.Cancelled, entry.Status);
        Assert.Equal("Ghi nhầm", entry.CancelReason);
    }

    [Fact]
    public void CancellingWithoutReasonIsRejected()
    {
        var entry = FundEntry.ManualReceipt("PT000001", Cash, 100_000, "Thu khác", Key, UserId, Now, Now);

        var error = Assert.Throws<BusinessRuleException>(() => entry.Cancel(UserId, " ", Now));

        Assert.Equal(CancelReasons.InvalidCode, error.Code);
    }

    // N33: huỷ lần hai không ghi thêm
    [Fact]
    public void CancellingTwiceIsRejected()
    {
        var entry = FundEntry.ManualReceipt("PT000001", Cash, 100_000, "Thu khác", Key, UserId, Now, Now);
        entry.Cancel(UserId, "Ghi nhầm", Now);

        var error = Assert.Throws<BusinessRuleException>(() => entry.Cancel(UserId, "Ghi nhầm", Now));

        Assert.Equal(CashbookErrors.FundEntryAlreadyCancelledCode, error.Code);
    }

    // M14: phiếu tự tạo từ đơn không huỷ tay, "Muốn huỷ, hãy huỷ hoá đơn"
    [Fact]
    public void SaleEntryCannotBeCancelledByHand()
    {
        var entry = FundEntry.ForSale("PT000001", Cash.Id, 10, 20, 500_000, "HD000001", UserId, Now);

        var error = Assert.Throws<BusinessRuleException>(() => entry.Cancel(UserId, "Ghi nhầm", Now));

        Assert.Equal(CashbookErrors.FundEntryNotManualCode, error.Code);
    }

    private static TEntity WithId<TEntity>(TEntity entity, long id)
    {
        typeof(TEntity).GetProperty("Id", BindingFlags.Instance | BindingFlags.Public)!.SetValue(entity, id);
        return entity;
    }
}
