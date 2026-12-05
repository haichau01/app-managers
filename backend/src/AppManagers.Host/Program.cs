using AppManagers.Host.Api;
using AppManagers.Host.Auth;
using AppManagers.Host.Commands;
using AppManagers.Host.Database;
using AppManagers.Host.Errors;
using AppManagers.Host.Frontend;
using AppManagers.Host.ReverseProxy;
using AppManagers.Host.Records;
using AppManagers.Host.Security;
using AppManagers.Host.Settings;
using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Security;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Records;
using AppManagers.Shared.Settings.Application;
using CarWash.Api;
using CarWash.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Không báo tên máy chủ web, để người ngoài khó đoán phần mềm đang chạy
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Services.AddReverseProxySupport(builder.Configuration);
builder.Services.AddApiProblemDetails();
builder.Services.AddApiJson();
builder.Services.AddHealthChecks();
builder.Services.AddFrontendHosting();
builder.Services.AddHttpContextAccessor();

// Lệnh trên máy chủ ghi nhật ký với nguồn ADMIN; trên app là người đăng nhập (T3)
var isInitCommand = args is [InitCommand.Name];
var isResetPasswordCommand = args is [ResetPasswordCommand.Name];
var isAdminCommand = isInitCommand || isResetPasswordCommand;
if (isAdminCommand)
{
    builder.Services.AddSingleton<ICurrentUser, AdminCurrentUser>();
}
else
{
    builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
}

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
builder.Services.AddAppManagersSecurity();
builder.Services.AddSessionAuthentication();
builder.Services.AddAuthAttemptLimits();
builder.Services.AddScoped<ShopInitializer>();
builder.Services.AddScoped<ShopSettingsService>();
builder.Services.AddScoped<AuditLogService>();
builder.Services.AddCarWashModule();

var app = builder.Build();

if (isInitCommand)
{
    await InitCommand.RunAsync(app.Services);
    return;
}

if (isResetPasswordCommand)
{
    await ResetPasswordCommand.RunAsync(app.Services);
    return;
}

// Đầu tiên, để mọi phần sau thấy đúng địa chỉ người gửi và https
app.UseForwardedHeaders();
app.UseSecurityHeaders();
app.UseApiProblemDetails();
app.UseOriginCheck();
app.UseFrontendFiles();
app.UseAuthentication();
app.UseAuthorization();

// Sau UseForwardedHeaders để chia theo địa chỉ thật của máy gửi, sau UseStatusCodePages để 429 thành ProblemDetails
app.UseRateLimiter();

app.MapHealthChecks("/api/health").WithMetadata(new HttpMethodMetadata([HttpMethods.Get])).AllowAnonymous();
app.MapAuthEndpoints();
app.MapUserEndpoints();
app.MapSettingsEndpoints();
app.MapAuditLogEndpoints();
app.MapCarWashEndpoints();

app.MapFrontendFallback();

app.Run();

// Một chỗ duy nhất liệt kê module có bảng; app và lệnh migrate cùng dùng
static IServiceCollection AddDatabase(IServiceCollection services, string connectionString) =>
    services
        .AddAppManagersPersistence(connectionString)
        .AddCarWashInfrastructure();
