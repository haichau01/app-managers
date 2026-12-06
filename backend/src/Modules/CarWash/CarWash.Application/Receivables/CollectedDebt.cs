namespace CarWash.Application.Receivables;

/// <summary>Một phân bổ thu nợ còn hiệu lực của hoá đơn: số tiền và quỹ đã nhận, để hoàn đúng quỹ (6.5 quy tắc 5).</summary>
public sealed record CollectedDebt(long AllocationId, long FundId, long Amount);
