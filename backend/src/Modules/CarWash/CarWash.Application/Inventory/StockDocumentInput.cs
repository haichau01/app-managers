using System.Diagnostics;
using CarWash.Domain.Inventory;

namespace CarWash.Application.Inventory;

/// <summary>Form M24. <see cref="FundId"/> là "Trả tiền từ quỹ", chỉ có ở phiếu nhập.</summary>
public sealed record StockDocumentInput(
    string IdempotencyKey,
    string Kind,
    string? SupplierName,
    string? Note,
    long? FundId,
    IReadOnlyList<StockDocumentLineInput> Lines);

/// <summary>
/// Một dòng M24. Nhập hàng: số lượng nhập và giá. Kiểm kho, tồn ban đầu: <see cref="Quantity"/> là số đếm,
/// <see cref="BookQuantity"/> là tồn sổ app đang thấy. Kiểm kho không có giá.
/// </summary>
public sealed record StockDocumentLineInput(long ProductId, decimal Quantity, long UnitPrice, decimal? BookQuantity);

/// <summary>Phiếu kho vừa ghi hoặc đã ghi từ lần gửi trước cùng mã chống trùng.</summary>
public sealed record StockDocumentResult(long Id, string Code);

/// <summary>Loại phiếu kho như API nhận (từ vựng, phần "Giá trị enum").</summary>
public static class StockDocumentKinds
{
    public const string Purchase = "PURCHASE";
    public const string Stocktake = "STOCKTAKE";
    public const string Opening = "OPENING";

    public static bool IsKnown(string kind) => kind is Purchase or Stocktake or Opening;

    internal static StockDocumentKind ToDomain(string kind) => kind switch
    {
        Purchase => StockDocumentKind.Purchase,
        Stocktake => StockDocumentKind.Stocktake,
        Opening => StockDocumentKind.Opening,
        _ => throw new UnreachableException($"Api phải kiểm tra loại phiếu {kind} bằng IsKnown trước."),
    };
}
