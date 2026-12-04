using AppManagers.Host.Auth;
using AppManagers.Host.Commands;
using AppManagers.Host.Database;
using AppManagers.Host.Errors;
using AppManagers.Host.Frontend;
using AppManagers.Host.ReverseProxy;
using AppManagers.Host.Security;
using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Abstractions;
using CarWash.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Không báo tên máy chủ web, để người ngoài khó đoán phần mềm đang chạy
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Services.AddReverseProxySupport(builder.Configuration);
builder.Services.AddApiProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddFrontendHosting();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

// Tài khoản PostgreSQL của app; thiếu thì không khởi động, thay vì lỗi lúc đang bán
var appConnectionString = builder.Configuration.GetConnectionString(AppConnectionString.Name);
if (string.IsNullOrWhiteSpace(appConnectionString))
{
    throw new InvalidOperationException(AppConnectionString.MissingMessage);
}

if (args is [MigrateCommand.Name])
{
    await MigrateCommand.RunAsync(builder.Configuration, appConnectionString, AddDatabase);
    return;
}

AddDatabase(builder.Services, appConnectionString);

var app = builder.Build();

// Đầu tiên, để mọi phần sau thấy đúng địa chỉ người gửi và https
app.UseForwardedHeaders();
app.UseSecurityHeaders();
app.UseApiProblemDetails();
app.UseFrontendFiles();

app.MapHealthChecks("/api/health").WithMetadata(new HttpMethodMetadata([HttpMethods.Get]));

app.MapFrontendFallback();

app.Run();

// Một chỗ duy nhất liệt kê module có bảng; app và lệnh migrate cùng dùng
static IServiceCollection AddDatabase(IServiceCollection services, string connectionString) =>
    services
        .AddAppManagersPersistence(connectionString)
        .AddCarWashInfrastructure();
