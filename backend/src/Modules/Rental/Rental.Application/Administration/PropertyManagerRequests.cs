using System.Globalization;
using System.Text;

namespace Rental.Application.Administration;

public sealed record CreatePropertyManagerRequest(long PropertyId, string Username, string? LastName, string FirstName, string Password)
{
    // Record tự in mọi thuộc tính khi ToString; lỡ ghi request vào log thì không lộ mật khẩu (mục 11.3)
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append(
            CultureInfo.InvariantCulture,
            $"PropertyId = {PropertyId}, Username = {Username}, LastName = {LastName}, FirstName = {FirstName}, Password = ***");
        return true;
    }
}

public sealed record UpdatePropertyManagerRequest(long PropertyId, string? LastName, string FirstName);

/// <summary>Một người được giao khu (PM14): quản lý khu, hoặc chủ tiệm được giao thêm khu.</summary>
/// <param name="Role">PROPERTY_MANAGER, OWNER; CASHIER khi chủ tiệm đã bị hạ vai trò, không còn vào được khu.</param>
/// <param name="Status">ACTIVE hoặc LOCKED.</param>
/// <param name="PropertyId">Null khi khu của quản lý khu đã bị xoá mà chưa giao khu khác (PF25).</param>
public sealed record PropertyManagerSummary(
    long UserId,
    string Username,
    string? LastName,
    string FirstName,
    string FullName,
    string Role,
    string Status,
    long? PropertyId,
    string? PropertyName);

public sealed record AssignableOwner(long UserId, string Username, string FullName);
