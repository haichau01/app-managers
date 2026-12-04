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
}
