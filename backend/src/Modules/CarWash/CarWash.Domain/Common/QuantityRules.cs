using AppManagers.Shared.Common;

namespace CarWash.Domain.Common;

/// <summary>Ô số lượng theo mục 5.3, dùng chung cho dòng đơn và dòng phiếu kho.</summary>
public static class QuantityRules
{
    public const string InvalidQuantityCode = "INVALID_QUANTITY";
    public const string FractionalQuantityNotAllowedCode = "FRACTIONAL_QUANTITY_NOT_ALLOWED";
    public const decimal MaxQuantity = 9_999.999m;

    // Tối đa 3 số lẻ: nhân với số này mà còn phần lẻ là quá
    private const decimal ThreeDecimalPlacesScale = 1_000m;

    /// <summary>Lớn hơn 0, tối đa 9.999,999, tối đa 3 số lẻ; sản phẩm tắt số lượng lẻ thì phải nguyên (F07).</summary>
    public static void RequireValid(decimal quantity, bool allowsFractionalQuantity, string productName)
    {
        if (quantity <= 0)
        {
            throw InvalidQuantity("lớn hơn 0");
        }

        RequireWithinLimits(quantity, allowsFractionalQuantity, productName, "lớn hơn 0");
    }

    /// <summary>Như <see cref="RequireValid"/> nhưng cho phép 0: số đếm khi kiểm kho, tồn ban đầu (M24).</summary>
    public static void RequireValidCount(decimal quantity, bool allowsFractionalQuantity, string productName)
    {
        if (quantity < 0)
        {
            throw InvalidQuantity("từ 0");
        }

        RequireWithinLimits(quantity, allowsFractionalQuantity, productName, "từ 0");
    }

    private static void RequireWithinLimits(decimal quantity, bool allowsFractionalQuantity, string productName, string minimumText)
    {
        if (quantity > MaxQuantity || quantity * ThreeDecimalPlacesScale % 1 != 0)
        {
            throw InvalidQuantity(minimumText);
        }

        if (!allowsFractionalQuantity && quantity % 1 != 0)
        {
            throw new BusinessRuleException(BusinessRuleKind.Invalid, FractionalQuantityNotAllowedCode, $"\"{productName}\" chỉ dùng số lượng nguyên.");
        }
    }

    private static BusinessRuleException InvalidQuantity(string minimumText) =>
        new(BusinessRuleKind.Invalid, InvalidQuantityCode, $"Số lượng phải {minimumText}, tối đa {MaxQuantity:0.###} và tối đa 3 chữ số sau dấu phẩy.");
}
