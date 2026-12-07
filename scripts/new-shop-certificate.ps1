# Tạo chứng chỉ HTTPS cho bộ thật theo mục 16.3: vào app bằng IP nội bộ, không cần tên miền.
#
#   ./scripts/new-shop-certificate.ps1 -LanIp 192.168.1.10 -RootFolder E:\shop-root-ca -OutputFolder C:\app-managers-prod\certs
#
# - Lần đầu tạo chứng chỉ gốc ở RootFolder (hạn 10 năm). Cài root.crt lên từng điện thoại bán hàng một lần.
#   Chứng chỉ gốc chỉ ký được cho IP nội bộ (nameConstraints): lỡ lộ khoá cũng không giả mạo được web ngoài Internet.
# - Mỗi lần chạy tạo chứng chỉ máy chủ mới cho LanIp, hạn 800 ngày (iPhone không nhận quá 825 ngày).
#   Hết hạn hoặc đổi IP thì chạy lại: dùng lại chứng chỉ gốc cũ, điện thoại không phải cài lại.
# - root.key là khoá giả mạo được web với mọi điện thoại đã cài: để RootFolder ngoài repo,
#   tốt nhất trên USB cất riêng; không gửi cho ai.
param(
    [Parameter(Mandatory)] [ipaddress] $LanIp,
    [Parameter(Mandatory)] [string] $RootFolder,
    [Parameter(Mandatory)] [string] $OutputFolder
)

$ErrorActionPreference = 'Stop'

$RootValidDays = 3650
$ServerValidDays = 800
# Mạng riêng theo RFC 1918; DNS chỉ cho tên .invalid, tức là không tên miền thật nào
$RootNameConstraints = 'critical,permitted;IP:10.0.0.0/255.0.0.0,permitted;IP:172.16.0.0/255.240.0.0,permitted;IP:192.168.0.0/255.255.0.0,permitted;DNS:invalid'

function Find-OpenSsl {
    # Bản mingw64 của Git for Windows nhận đối số như chương trình Windows thường
    $candidates = @(
        "$env:ProgramFiles\Git\mingw64\bin\openssl.exe",
        "$env:ProgramFiles\Git\usr\bin\openssl.exe"
    )
    $found = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($found) { return $found }
    $onPath = Get-Command openssl -ErrorAction SilentlyContinue
    if ($onPath) { return $onPath.Source }
    throw 'Không tìm thấy openssl. Cài Git for Windows (có sẵn openssl) rồi chạy lại.'
}

function Invoke-OpenSsl {
    param([string[]] $Arguments)
    & $script:OpenSsl @Arguments
    if ($LASTEXITCODE -ne 0) { throw "openssl lỗi: $($Arguments -join ' ')" }
}

function Write-Config {
    param([string] $Path, [string] $Content)
    # openssl không đọc được UTF-8 có BOM, PowerShell 5.1 lại mặc định ghi BOM
    [System.IO.File]::WriteAllText($Path, $Content, (New-Object System.Text.UTF8Encoding $false))
}

$script:OpenSsl = Find-OpenSsl
New-Item -ItemType Directory -Force $RootFolder, $OutputFolder | Out-Null
$workFolder = New-Item -ItemType Directory -Path (Join-Path ([System.IO.Path]::GetTempPath()) "shop-cert-$([guid]::NewGuid())")

try {
    $rootKey = Join-Path $RootFolder 'root.key'
    $rootCert = Join-Path $RootFolder 'root.crt'

    # Chỉ còn một trong hai file (chép thiếu): tạo mới sẽ ghi đè file còn lại, mọi điện thoại phải cài lại gốc
    if ((Test-Path $rootKey) -ne (Test-Path $rootCert)) {
        throw "Thư mục $RootFolder chỉ có một trong hai file root.key, root.crt. Chép đủ cả hai rồi chạy lại."
    }

    if (-not (Test-Path $rootCert)) {
        $rootConfig = Join-Path $workFolder 'root.cnf'
        Write-Config $rootConfig @"
[req]
prompt = no
distinguished_name = subject
x509_extensions = root_extensions
[subject]
CN = App Managers Shop Root
[root_extensions]
basicConstraints = critical,CA:TRUE,pathlen:0
keyUsage = critical,keyCertSign,cRLSign
subjectKeyIdentifier = hash
nameConstraints = $RootNameConstraints
"@
        Invoke-OpenSsl @('genpkey', '-algorithm', 'EC', '-pkeyopt', 'ec_paramgen_curve:P-256', '-out', $rootKey)
        Invoke-OpenSsl @('req', '-x509', '-new', '-key', $rootKey, '-sha256', '-days', $RootValidDays, '-config', $rootConfig, '-out', $rootCert)
        Write-Host "Đã tạo chứng chỉ gốc: $rootCert"
    }
    else {
        Write-Host "Dùng lại chứng chỉ gốc: $rootCert"
    }

    # Tạo và kiểm tra ở thư mục tạm, xong mới chép đè: lỗi giữa chừng thì cặp khoá đang chạy vẫn nguyên
    $serverKey = Join-Path $workFolder 'server.key'
    $serverCert = Join-Path $workFolder 'server.crt'
    $serverRequest = Join-Path $workFolder 'server.csr'
    $serverConfig = Join-Path $workFolder 'server.cnf'
    Write-Config $serverConfig @"
[req]
prompt = no
distinguished_name = subject
[subject]
CN = App Managers Shop Server
[server_extensions]
basicConstraints = critical,CA:FALSE
keyUsage = critical,digitalSignature
extendedKeyUsage = serverAuth
subjectAltName = IP:$LanIp
authorityKeyIdentifier = keyid
"@
    Invoke-OpenSsl @('genpkey', '-algorithm', 'EC', '-pkeyopt', 'ec_paramgen_curve:P-256', '-out', $serverKey)
    Invoke-OpenSsl @('req', '-new', '-key', $serverKey, '-config', $serverConfig, '-out', $serverRequest)
    Invoke-OpenSsl @('x509', '-req', '-in', $serverRequest, '-CA', $rootCert, '-CAkey', $rootKey, '-CAcreateserial',
        '-sha256', '-days', $ServerValidDays, '-extfile', $serverConfig, '-extensions', 'server_extensions', '-out', $serverCert)
    Invoke-OpenSsl @('verify', '-CAfile', $rootCert, $serverCert)
    Copy-Item $serverKey, $serverCert -Destination $OutputFolder -Force

    $expiresOn = (Get-Date).AddDays($ServerValidDays).ToString('dd/MM/yyyy')
    Write-Host "Đã tạo chứng chỉ máy chủ cho $LanIp ở $OutputFolder, hết hạn khoảng $expiresOn."
    Write-Host 'Đặt lịch nhắc tạo lại trước ngày hết hạn 30 ngày (mục 16.3).'
}
finally {
    Remove-Item -Recurse -Force $workFolder
}
