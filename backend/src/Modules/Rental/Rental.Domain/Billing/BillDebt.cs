namespace Rental.Domain.Billing;

/// <summary>Số còn nợ của một hoá đơn chưa huỷ (17.5 quy tắc 12).</summary>
/// <param name="Period">Ngày đầu của tháng.</param>
public sealed record BillDebt(long BillId, DateOnly Period, long Amount);
