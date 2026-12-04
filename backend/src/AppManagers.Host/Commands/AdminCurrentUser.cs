using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Records;

namespace AppManagers.Host.Commands;

/// <summary>Lệnh chạy trên máy chủ (init, reset-password): nhật ký ghi nguồn ADMIN, không có người dùng (T3).</summary>
public sealed class AdminCurrentUser : ICurrentUser
{
    public ActorType ActorType => ActorType.Admin;

    public long? UserId => null;
}
