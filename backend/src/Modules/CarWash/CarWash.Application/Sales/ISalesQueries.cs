namespace CarWash.Application.Sales;

/// <summary>Phần đọc của đơn hàng. Không theo dõi để sửa. Quyền theo ngày của thu ngân kiểm tra ở use case.</summary>
public interface ISalesQueries
{
    Task<OrderDetail?> FindOrderAsync(long orderId, CancellationToken cancellationToken);

    /// <summary>Phiếu thu, phiếu chi hoàn tiền của đơn, theo thứ tự ghi. Chỉ cho chủ tiệm.</summary>
    Task<IReadOnlyList<OrderFundEntry>> ListOrderFundEntriesAsync(long orderId, CancellationToken cancellationToken);

    /// <summary>Hoá đơn trong Thùng rác xoá sau <paramref name="deletedAfter"/>, mới xoá trước (F54).</summary>
    Task<IReadOnlyList<DeletedInvoice>> ListDeletedInvoicesAsync(DateTimeOffset deletedAfter, CancellationToken cancellationToken);

    /// <param name="cashierToday">
    /// Có khi người xem là thu ngân: tab Đã huỷ chỉ lấy hoá đơn bán và huỷ trong ngày này, và đơn lưu tạm huỷ trong ngày này (bảng 2.2).
    /// </param>
    Task<OrderListPage> ListOrdersAsync(OrderListFilter filter, DateOnly? cashierToday, CancellationToken cancellationToken);
}
