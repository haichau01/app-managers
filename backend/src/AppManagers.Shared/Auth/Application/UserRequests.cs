using System.Globalization;
using System.Text;
using AppManagers.Shared.Auth.Domain;

namespace AppManagers.Shared.Auth.Application;

public sealed record CreateUserRequest(string Username, string? LastName, string FirstName, string Password, UserRole Role)
{
    // Record tự in mọi thuộc tính khi ToString; lỡ ghi request vào log thì không lộ mật khẩu (mục 11.3)
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append(CultureInfo.InvariantCulture, $"Username = {Username}, LastName = {LastName}, FirstName = {FirstName}, Password = ***, Role = {Role}");
        return true;
    }
}

/// <summary>T28: chỉ họ tên và vai trò; tên đăng nhập không đổi.</summary>
public sealed record UpdateUserRequest(string? LastName, string FirstName, UserRole Role);
