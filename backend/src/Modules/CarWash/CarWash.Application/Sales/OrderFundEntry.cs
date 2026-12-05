namespace CarWash.Application.Sales;

/// <summary>
/// Một phiếu quỹ của đơn ở M09, chỉ chủ tiệm xem (M09: "phiếu quỹ liên quan (chủ tiệm)"). Chiều là IN hoặc OUT;
/// loại là SALE hoặc REFUND (từ vựng, phần "Giá trị enum").
/// </summary>
public sealed record OrderFundEntry(
    long Id,
    string Code,
    string Kind,
    string Direction,
    string FundName,
    long Amount,
    DateTimeOffset OccurredAt,
    string Status);
