using AppManagers.Shared.Records;

namespace AppManagers.Shared.Abstractions;

/// <summary>
/// Ai đang làm thay đổi, để ghi nhật ký (mục 9.3, nhat_ky.nguon). Trên app là người đăng nhập;
/// lệnh chạy trên máy chủ là admin, không có người dùng (T3).
/// </summary>
public interface ICurrentUser
{
    ActorType ActorType { get; }

    /// <summary>Chỉ có khi <see cref="ActorType"/> là <see cref="ActorType.User"/>.</summary>
    long? UserId { get; }
}
