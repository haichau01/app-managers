namespace AppManagers.Shared.Abstractions;

/// <summary>
/// Ghi nhật ký thay đổi trong cùng transaction với thay đổi đó: thay đổi bị huỷ thì nhật ký cũng không còn (mục 9.3, nhat_ky).
/// </summary>
public interface IAuditLogger
{
    /// <summary>
    /// Thêm một dòng nhật ký, lưu khi transaction lưu. Bản ghi mới phải lưu trước để có id
    /// (<see cref="IUnitOfWork.SaveChangesAsync"/>).
    /// </summary>
    /// <param name="action">Việc đã làm, chữ hoa tiếng Anh theo từ vựng, ví dụ CANCEL_INVOICE.</param>
    /// <param name="entityType">Tên bảng của bản ghi bị tác động, ví dụ orders.</param>
    /// <param name="oldValues">Giá trị trước khi đổi, ghi thành JSON. Không truyền mật khẩu, mã băm mật khẩu hay cookie.</param>
    /// <param name="newValues">Giá trị sau khi đổi, như <paramref name="oldValues"/>.</param>
    void Log(string action, string entityType, long entityId, object? oldValues, object? newValues);

    /// <summary>
    /// Như <see cref="Log"/>, nhưng người làm là <paramref name="userId"/>, không phải người đang đăng nhập.
    /// Dùng khi chưa có phiên, ví dụ ghi lần đăng nhập vừa được (mục 11.5).
    /// </summary>
    void LogByUser(long userId, string action, string entityType, long entityId, object? oldValues, object? newValues);

    /// <summary>Như <see cref="Log"/>, nhưng app tự làm, không do ai bấm, ví dụ khoá tạm sau 5 lần sai mật khẩu.</summary>
    void LogBySystem(string action, string entityType, long entityId, object? oldValues, object? newValues);
}
