using AppManagers.Shared.Common;
using CarWash.Domain.Common;

namespace CarWash.Domain.Sales;

/// <summary>Một dòng của đơn đang nhập: sản phẩm, số lượng, đơn giá, giảm giá dòng, ghi chú (M04, M05).</summary>
public sealed record DraftLine
{
    public const int MaxNoteLength = 200;
    public const string InvalidNoteCode = "INVALID_NOTE";

    private DraftLine(SoldProduct product, decimal quantity, long unitPrice, LineDiscount? discount, string? note)
    {
        Product = product;
        Quantity = quantity;
        UnitPrice = unitPrice;
        Discount = discount;
        Note = note;
    }

    public SoldProduct Product { get; }

    public decimal Quantity { get; }

    public long UnitPrice { get; }

    public LineDiscount? Discount { get; }

    public string? Note { get; }

    /// <summary>Kiểm tra số lượng (5.3, F07) và ghi chú tối đa 200 ký tự (M05). Mức giảm kiểm tra khi tính tiền.</summary>
    public static DraftLine Create(
        SoldProduct product,
        bool allowsFractionalQuantity,
        decimal quantity,
        long unitPrice,
        LineDiscount? discount,
        string? note)
    {
        QuantityRules.RequireValid(quantity, allowsFractionalQuantity, product.ProductName);
        var validNote = NameRules.Normalize(note);
        if (validNote.Length > MaxNoteLength)
        {
            throw new BusinessRuleException(BusinessRuleKind.Invalid, InvalidNoteCode, $"Ghi chú tối đa {MaxNoteLength} ký tự.");
        }

        // T38: giảm 0 coi như không giảm, dòng đơn không ghi "Giảm 0đ"
        return new DraftLine(product, quantity, unitPrice, IsZero(discount, unitPrice) ? null : discount, validNote.Length == 0 ? null : validNote);
    }

    /// <summary>
    /// Chép một dòng đã bán sang đơn tạo lại (4.4): giữ số lượng, đơn giá, giảm giá, ghi chú như lúc bán. Không kiểm tra lại số
    /// lượng lẻ: dòng đã hợp lệ khi bán, công tắc của sản phẩm có thể đã đổi sau đó.
    /// </summary>
    internal static DraftLine CopyOf(OrderLine line, SoldProduct product) =>
        new(product, line.Quantity, line.UnitPrice, line.Discount, line.Note);

    private static bool IsZero(LineDiscount? discount, long unitPrice) => discount switch
    {
        AmountLineDiscount amount => amount.Amount == 0,
        PercentLineDiscount percent => percent.Percent == 0,
        NewPriceLineDiscount newPrice => newPrice.NewPrice == unitPrice,
        _ => false,
    };
}
