using CarWash.Domain.Sales;

namespace AppManagers.UnitTests.CarWash.Sales;

/// <summary>Mục 4.10, quy tắc 8: phần dư lấy từ tiền mặt trước, rồi từ khoản sau cùng; thu thiếu cộng vào giảm cả đơn.</summary>
public sealed class PendingOrderSettlementTests
{
    // Ví dụ quy tắc 8: thực giữ 95.000đ, máy chủ tính 90.000đ thì thu khác 5.000đ
    [Fact]
    public void ExcessComesFromCashFirst()
    {
        var taken = PendingOrderSettlement.TakeExcess([new KeptAmount(IsCash: false, 45_000), new KeptAmount(IsCash: true, 50_000)], 5_000);

        Assert.Equal([0L, 5_000L], taken);
    }

    [Fact]
    public void ExcessBeyondCashComesFromTheLastParts()
    {
        var kept = new[] { new KeptAmount(false, 30_000), new KeptAmount(true, 2_000), new KeptAmount(false, 20_000) };

        var taken = PendingOrderSettlement.TakeExcess(kept, 25_000);

        Assert.Equal([3_000L, 2_000L, 20_000L], taken);
    }

    // Ví dụ quy tắc 8: thực giữ 85.000đ, máy chủ tính 90.000đ thì giảm thêm 5.000đ; T39: đang giảm % thì đổi sang VNĐ
    [Fact]
    public void ShortfallIsAddedToTheOrderDiscountInDong()
    {
        var discount = PendingOrderSettlement.DiscountWithShortfall(currentOrderDiscountAmount: 10_000, shortfall: 5_000);

        Assert.Equal(new AmountOrderDiscount(15_000), discount);
    }
}
