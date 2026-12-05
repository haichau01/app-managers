namespace CarWash.Domain.Sales;

/// <summary>Nội dung người dùng nhập cho một đơn lưu tạm (M04). Máy chủ tự tính tiền từ đây (6.1).</summary>
public sealed record DraftContent(OrderContact Contact, OrderDiscount? OrderDiscount, IReadOnlyList<DraftLine> Lines);
