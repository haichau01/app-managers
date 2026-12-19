using AppManagers.Host;
using AppManagers.Host.Api;
using AppManagers.Host.Auth;
using AppManagers.Host.Backup;
using AppManagers.Host.Commands;
using AppManagers.Host.Database;
using AppManagers.Host.Errors;
using AppManagers.Host.Frontend;
using AppManagers.Host.ReverseProxy;
using AppManagers.Host.Records;
using AppManagers.Host.Security;
using AppManagers.Host.Settings;
using AppManagers.Infrastructure.Backup;
using AppManagers.Infrastructure.Persistence;
using AppManagers.Infrastructure.Security;
using AppManagers.Shared.Abstractions;
using CarWash.Api;
using CarWash.Infrastructure;
using Rental.Api;
using Rental.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Không báo tên máy chủ web, để người ngoài khó đoán phần mềm đang chạy
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    // Mặc định 30 MB để người lạ làm đầy bộ nhớ; API cần nhiều hơn (ảnh CCCD) tự đặt mức riêng
    options.Limits.MaxRequestBodySize = 256 * 1024;
});

builder.Services.AddReverseProxySupport(builder.Configuration);
builder.Services.AddApiProblemDetails();
builder.Services.AddApiJson();
builder.Services.AddHealthChecks();
builder.Services.AddFrontendHosting();
builder.Services.AddHttpContextAccessor();

// Lệnh trên máy chủ ghi nhật ký với nguồn ADMIN; trên app là người đăng nhập (T3)
var isInitCommand = args is [InitCommand.Name];
var isCreateSuperAdminCommand = args is [CreateSuperAdminCommand.Name];
var isResetPasswordCommand = args is [ResetPasswordCommand.Name];
var isResetTestDataCommand = args is [ResetTestDataCommand.Name, ..];
var isImportBackupCommand = args is [ImportBackupCommand.Name, ..];
var isAdminCommand =
    isInitCommand || isCreateSuperAdminCommand || isResetPasswordCommand || isResetTestDataCommand || isImportBackupCommand;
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

// Xoá dữ liệu thử cần quyền TRUNCATE và xoá bảng chỉ thêm, tài khoản của app không có (mục 4.7 bước 5)
var databaseConnectionString = isResetTestDataCommand ? OwnerConnectionString.Require(builder.Configuration) : appConnectionString;
AddDatabase(builder.Services, databaseConnectionString);
builder.Services.AddAppManagersSecurity();
builder.Services.AddBackup();
builder.Services.AddSharedUseCases();
builder.Services.AddSessionAuthentication();
builder.Services.AddAuthAttemptLimits();
builder.Services.AddCarWashModule();
builder.Services.AddRentalModule();

var app = builder.Build();

if (isInitCommand)
{
    await InitCommand.RunAsync(app.Services);
    return;
}

if (isCreateSuperAdminCommand)
{
    await CreateSuperAdminCommand.RunAsync(app.Services);
    return;
}

if (isResetPasswordCommand)
{
    await ResetPasswordCommand.RunAsync(app.Services);
    return;
}

if (isResetTestDataCommand)
{
    await ResetTestDataCommand.RunAsync(app.Services, args.ElementAtOrDefault(1), OwnerConnectionString.DatabaseNameOf(databaseConnectionString));
    return;
}

if (isImportBackupCommand)
{
    await ImportBackupCommand.RunAsync(app.Services, args.ElementAtOrDefault(1), args.ElementAtOrDefault(2));
    return;
}

AllowedHostsGuard.EnsureRestricted(app.Configuration, app.Environment);

// Đầu tiên, để mọi phần sau thấy đúng địa chỉ người gửi và https
app.UseForwardedHeaders();
app.UseSecurityHeaders();
app.UseApiProblemDetails();
app.UseOriginCheck();
app.UseBackupImportBlocking();
app.UseFrontendFiles();
app.UseAuthentication();
app.UseAuthorization();

// /api/health: app còn chạy; /api/health/database: cả cơ sở dữ liệu, để dịch vụ theo dõi gọi
app.MapHealthChecks("/api/health").WithMetadata(new HttpMethodMetadata([HttpMethods.Get])).AllowAnonymous();
app.MapGet("/api/health/database", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
    await dbContext.Database.CanConnectAsync(cancellationToken) ? Results.Ok() : Results.StatusCode(StatusCodes.Status503ServiceUnavailable)).AllowAnonymous();
app.MapAuthEndpoints();
app.MapUserEndpoints();
app.MapSettingsEndpoints();
app.MapAuditLogEndpoints();
app.MapBackupEndpoints();
app.MapCarWashEndpoints();
app.MapRentalEndpoints();

app.MapFrontendFallback();

app.Run();

// Một chỗ duy nhất liệt kê module có bảng; app và lệnh migrate cùng dùng
static IServiceCollection AddDatabase(IServiceCollection services, string connectionString) =>
    services
        .AddAppManagersPersistence(connectionString)
        .AddCarWashInfrastructure()
        .AddRentalInfrastructure();
