using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

/// <summary>Một dòng danh sách người dùng ở M20. Không có mã băm mật khẩu hay số lần sai.</summary>
public sealed record UserSummary(long Id, string Username, string? LastName, string FirstName, string FullName, UserRole Role, UserStatus Status);
