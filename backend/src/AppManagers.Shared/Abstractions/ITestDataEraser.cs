namespace AppManagers.Shared.Abstractions;

/// <summary>
/// Dữ liệu thử của một module, xoá một lần bằng lệnh reset-test-data trước khi bán thật (mục 4.7 bước 5).
/// Phần chung không biết bảng của module nên chỉ gọi eraser của module admin chọn.
/// </summary>
public interface ITestDataEraser
{
    /// <summary>Tên admin gõ sau lệnh, ví dụ <c>reset-test-data car-wash</c>.</summary>
    string ModuleName { get; }

    /// <summary>Việc ghi nhật ký, riêng từng module: đơn ngoại tuyến của rửa xe chỉ xét lần xoá của rửa xe (4.10 quy tắc 5).</summary>
    string ResetAction { get; }

    /// <summary>Loại mã của dữ liệu bị xoá (đơn, hoá đơn, phiếu); bộ đếm của các mã này về đầu. Mã của dữ liệu giữ lại không có ở đây.</summary>
    Task<IReadOnlyList<string>> ListCodePrefixesAsync(CancellationToken cancellationToken);

    /// <summary>Số dòng sẽ bị xoá theo tên bảng, để admin xem trước khi xác nhận.</summary>
    Task<IReadOnlyDictionary<string, long>> CountAsync(CancellationToken cancellationToken);

    /// <summary>Xoá dữ liệu phát sinh, đưa số dư, tồn và giá vốn về 0.</summary>
    /// <param name="today">Ngày xoá theo giờ Việt Nam, làm ngày bắt đầu mới của quỹ.</param>
    /// <returns>Số dòng đã xoá theo tên bảng, để ghi nhật ký và báo admin.</returns>
    Task<IReadOnlyDictionary<string, long>> EraseAsync(DateOnly today, CancellationToken cancellationToken);
}
