# Tạo migration mới cho AppDbContext (mục 10 thiết kế source base).
# Luôn lưu ở AppManagers.Infrastructure và dựng app từ AppManagers.Host, để model gồm cả bảng của mọi module.
#   ./scripts/add-migration.ps1 AddCustomerNote
# Chỉ tạo file, không chạy migration lên cơ sở dữ liệu nào. Chạy migration bằng lệnh migrate.
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[A-Z][A-Za-z0-9]+$')]
    [string] $Name
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent $PSScriptRoot

# App đòi chuỗi kết nối để khởi động. Tạo migration không cần kết nối, nên trỏ tới chỗ không có gì,
# để lệnh này không bao giờ chạm cơ sở dữ liệu thật dù máy có đặt user-secrets
$env:ConnectionStrings__App = 'Host=127.0.0.1;Port=1;Database=unused;Username=unused'

Push-Location $repositoryRoot
try {
    dotnet tool restore
    dotnet ef migrations add $Name `
        --project backend/src/AppManagers.Infrastructure `
        --startup-project backend/src/AppManagers.Host `
        --output-dir Persistence/Migrations
    if ($LASTEXITCODE -ne 0) { throw "dotnet ef migrations add lỗi, mã $LASTEXITCODE" }
}
finally {
    Pop-Location
    Remove-Item Env:ConnectionStrings__App
}
