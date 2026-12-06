namespace CarWash.Domain.Receivables;

/// <summary>Một hoá đơn còn nợ: phần còn nợ theo mục 6.5 quy tắc 1, và giờ hoàn tất để trừ hoá đơn cũ nhất trước.</summary>
public sealed record InvoiceDebt(long OrderId, DateTimeOffset CompletedAt, long Remaining);
