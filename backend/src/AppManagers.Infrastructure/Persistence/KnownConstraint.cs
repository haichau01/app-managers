using AppManagers.Shared.Common;

namespace AppManagers.Infrastructure.Persistence;

/// <summary>
/// Ràng buộc PostgreSQL mà lỗi của nó là lỗi nghiệp vụ, ví dụ hai máy cùng thêm một tên danh mục.
/// <see cref="UnitOfWork"/> đổi vi phạm ràng buộc này thành <see cref="BusinessRuleException"/>; ràng buộc lạ vẫn là lỗi 500
/// (mục 5 thiết kế source base). Phần chung và từng module tự đăng ký ràng buộc của mình.
/// </summary>
/// <param name="Name">Tên ràng buộc hoặc chỉ mục trong cơ sở dữ liệu.</param>
/// <param name="ToError">Lỗi nghiệp vụ giống lỗi code tự kiểm tra trả về, để người dùng thấy cùng một câu.</param>
public sealed record KnownConstraint(string Name, Func<BusinessRuleException> ToError);
