namespace Rental.Application.Abstractions;

/// <summary>Ghi nhật ký vào bảng riêng của phòng trọ, cùng transaction với thay đổi.</summary>
public interface IRentalAuditLogger
{
    /// <param name="propertyId">Khu thấy được dòng này. Không ghi tên khu khác vào giá trị (mục 17.2).</param>
    /// <param name="newValues">Không truyền mật khẩu, số CCCD, ảnh (mục 17.8).</param>
    void Log(long propertyId, string action, string entityType, long entityId, object? oldValues, object? newValues);

    /// <summary>Việc app tự làm sau này theo lệnh của một người, lúc không có ai đăng nhập.</summary>
    void LogOnBehalfOf(long userId, long propertyId, string action, string entityType, long entityId, object? oldValues, object? newValues);
}
