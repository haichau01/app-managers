namespace AppManagers.Host.Frontend;

/// <summary>
/// Đúng khi đường dẫn không phải "api" hay "api/...", để đường dẫn API sai không nhận trang React.
/// "api-docs" vẫn là trang React. Trang gốc "/" không có giá trị nên cũng đúng.
/// </summary>
internal sealed class NotApiRouteConstraint : IRouteConstraint
{
    public const string Name = "notApi";

    private const string ApiSegment = "api";

    public bool Match(
        HttpContext? httpContext,
        IRouter? route,
        string routeKey,
        RouteValueDictionary values,
        RouteDirection routeDirection)
    {
        var path = values.GetValueOrDefault(routeKey)?.ToString();
        if (string.IsNullOrEmpty(path))
        {
            return true;
        }

        var firstSegment = path.Split('/', 2)[0];
        return !firstSegment.Equals(ApiSegment, StringComparison.OrdinalIgnoreCase);
    }
}
