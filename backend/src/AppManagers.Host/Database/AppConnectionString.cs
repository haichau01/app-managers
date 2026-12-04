namespace AppManagers.Host.Database;

internal static class AppConnectionString
{
    public const string Name = "App";

    public const string MissingMessage =
        "Thiếu chuỗi kết nối ConnectionStrings:App. Lúc lập trình đặt bằng dotnet user-secrets; "
        + "trong Docker đặt biến môi trường ConnectionStrings__App.";
}
