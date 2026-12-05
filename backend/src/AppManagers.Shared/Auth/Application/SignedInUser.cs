using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

/// <summary>Người đang đăng nhập của một yêu cầu.</summary>
public sealed record SignedInUser(long UserId, long SessionId, string FirstName, string FullName, UserRole Role);
