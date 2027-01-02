using CarWash.Domain.Receivables;

namespace CarWash.Domain.Sales;

/// <summary>
/// Các bước kiểm tra khi nhận yêu cầu thanh toán, theo đúng thứ tự mục 4.3. Gọi sau khi đã khoá đơn.
/// Bước 1 (đơn chờ xử lý) ở <c>CheckoutHandler</c>, vì cần đọc đơn chờ.
/// </summary>
public static class CheckoutPolicy
{
    /// <param name="order">Đơn có mã chống trùng của lần thanh toán; trống nếu đơn chưa từng lưu.</param>
    /// <param name="expectedVersion">Phiên bản đơn lưu tạm app đang giữ; trống nếu đơn chưa từng lưu.</param>
    public static CheckoutDecision Decide(Order? order, string paymentAttemptId, int? expectedVersion)
    {
        if (order is null)
        {
            return expectedVersion is null ? CheckoutDecision.Proceed : CheckoutDecision.Reject(SalesErrors.OrderVersionConflict());
        }

        // F54: hoá đơn trong Thùng rác vẫn giữ mã chống trùng, gửi lại không được thành hoá đơn mới
        if (order.TrashEntryId is not null)
        {
            return CheckoutDecision.Reject(SalesErrors.InvoiceDeleted());
        }

        // Bước 2: đã có hoá đơn, cùng mã lần thanh toán: gửi lại, trả hoá đơn với trạng thái hiện tại (kể cả đã huỷ sau đó)
        if (order.InvoiceCode is not null && order.PaymentAttemptId == paymentAttemptId)
        {
            return CheckoutDecision.Replay(order.Id);
        }

        // Bước 3: đã có hoá đơn chưa huỷ, khác mã: máy khác đã thu
        if (order.Status == OrderStatus.Completed)
        {
            return CheckoutDecision.Reject(SalesErrors.AlreadyPaid(order.Id, order.CompletedAt!.Value));
        }

        // Bước 4: đơn đã huỷ
        if (order.Status == OrderStatus.Cancelled)
        {
            return CheckoutDecision.Reject(SalesErrors.OrderCancelled());
        }

        // Bước 5: đơn lưu tạm có phiên bản khác bản trên máy
        return order.Version == expectedVersion
            ? CheckoutDecision.Proceed
            : CheckoutDecision.Reject(SalesErrors.OrderVersionConflict(order.Id));
    }

    /// <summary>
    /// Bước 6: có ghi nợ mà khách chưa được phép nợ, và người thu là thu ngân: từ chối (NT17, mục 4.8). Khách nợ phải còn dùng
    /// và có số điện thoại hoặc biển số để tìm lại được, kể cả khi chủ tiệm ghi nợ. Gọi sau khi đã khoá khách.
    /// </summary>
    public static void EnsureMayOweDebt(Customer debtor, bool collectorIsOwner)
    {
        if (!debtor.IsActive)
        {
            throw SalesErrors.DebtorInactive();
        }

        if (debtor.Phone is null && debtor.LicensePlate is null)
        {
            throw CustomerErrors.DebtorNotIdentifiable();
        }

        if (!collectorIsOwner && !debtor.CanOweDebt)
        {
            throw SalesErrors.DebtNotAllowed();
        }
    }
}
