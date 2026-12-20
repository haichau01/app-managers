# Cài trên máy tại tiệm

Cài app để dùng thật trên một máy Windows 11 đặt ở tiệm. Điện thoại vào app qua Wi-Fi của tiệm, không vào được từ bên ngoài. Cần vào từ ngoài thì dùng [VPS](install-vps.md).

Thay các giá trị ví dụ bằng của bạn:

| Ví dụ | Nghĩa |
|---|---|
| `192.168.1.10` | IP của máy chủ trong Wi-Fi |
| `E:` | Ổ USB cất riêng |
| `C:\app-managers-prod` | Thư mục bộ thật, nằm **ngoài** repo |
| `1.0.0` | Phiên bản cần cài, xem [CHANGELOG](../../CHANGELOG.md) |

Bộ thật và bộ thử tách hẳn nhau (tên, cổng, mật khẩu, dữ liệu), nên chạy được trên cùng một máy.

## 1. Chuẩn bị máy (một lần)

1. **Phần mềm:** cài Docker Desktop và Git for Windows, chép repo này về máy.
2. **IP cố định:** trong trang quản lý bộ phát Wi-Fi, giữ cố định IP cho máy này (DHCP reservation). Nên nối bằng dây mạng. Sau khi bán thật **không đổi IP**: điện thoại coi địa chỉ mới là app khác, đơn chưa gửi không tự chuyển sang.
3. **Tự chạy:** trong Docker Desktop, **Settings → General**, bật "Start Docker Desktop when you sign in". Docker chỉ chạy sau khi có người đăng nhập Windows.
4. **Không ngủ:** **Settings → System → Power**, khi cắm điện không bao giờ ngủ. Laptop thì đặt đóng nắp không làm gì.
5. **Cập nhật Windows:** **Settings → Windows Update → Advanced options → Active hours**, đặt trùng giờ bán.
6. **An toàn:** đặt mật khẩu Windows, bật mã hoá ổ đĩa nếu máy hỗ trợ, cất khoá khôi phục ở ngoài máy. Nên có bộ lưu điện cho máy và bộ phát Wi-Fi.
7. **Mạng:** đặt mạng của tiệm là **Private** trong **Settings → Network & internet**. Khách dùng mạng Wi-Fi khác.
8. **Tường lửa:** mở PowerShell bằng quyền Administrator, cho cổng 443 ở mạng riêng:

   ```powershell
   New-NetFirewallRule -DisplayName "App Managers HTTPS" -Direction Inbound -Protocol TCP -LocalPort 443 -Profile Private -Action Allow
   ```

   Windows hỏi quyền cho Docker thì chỉ chọn **Private networks**. Không mở cổng trên bộ phát Wi-Fi ra Internet.

## 2. Chuẩn bị sao lưu (một lần)

Làm [phần 2 của hướng dẫn sao lưu](backup-and-restore.md#2-bật-sao-lưu-tự-động), ghi lại các giá trị cho `.env`.

## 3. Tạo chứng chỉ HTTPS

Ở thư mục gốc repo:

```powershell
./scripts/new-shop-certificate.ps1 -LanIp 192.168.1.10 -RootFolder E:\shop-root-ca -OutputFolder C:\app-managers-prod\certs
```

- Trong USB có `root.crt` để cài lên điện thoại, và `root.key` là khoá bí mật. Ai có `root.key` giả mạo được trang web với các điện thoại đã cài, nên cất USB riêng và không gửi cho ai.
- Chứng chỉ máy chủ có hạn 800 ngày. Đặt lịch nhắc trước 30 ngày. Gia hạn: cắm USB đó, chạy lại lệnh trên, rồi chạy `docker compose restart caddy` ở thư mục bộ thật. Điện thoại không phải cài lại.

## 4. Cài app (một lần)

1. Ở thư mục gốc repo, lấy đúng phiên bản, chép cấu hình và build:

   ```powershell
   git checkout v1.0.0
   New-Item -ItemType Directory -Force C:\app-managers-prod
   Copy-Item deploy\prod\compose.yml, deploy\prod\Caddyfile C:\app-managers-prod\
   Copy-Item deploy\prod\.env.example C:\app-managers-prod\.env
   Copy-Item -Recurse deploy\postgres\initdb C:\app-managers-prod\initdb
   docker build -t app-managers:1.0.0 .
   docker build -t app-managers-db:1.0.0 deploy/postgres
   ```

2. Sửa `C:\app-managers-prod\.env`:

   | Biến | Giá trị |
   |---|---|
   | `APP_VERSION` | `1.0.0` |
   | `LAN_IP` | `192.168.1.10` |
   | `POSTGRES_PASSWORD`, `APP_DB_PASSWORD` | Hai mật khẩu mới khác nhau, chỉ chữ và số, khác bộ thử |
   | Các biến còn trống | Giá trị sao lưu ở phần 2 |

   Cất một bản `.env` và thư mục `certs` trên USB.

3. Tạo dữ liệu và bật app:

   ```powershell
   cd C:\app-managers-prod
   docker volume create app-managers-prod-db
   docker compose up -d --wait db
   docker compose run --rm migrate
   docker compose run --rm app init
   docker compose run --rm app create-super-admin
   docker compose up -d
   ```

   `init` tạo tiệm và chủ tiệm đầu tiên. `create-super-admin` tạo tài khoản cấp cao nhất, cần cho phòng trọ, nhật ký và tải bản sao lưu.

## 5. Cài chứng chỉ lên điện thoại

Chép `root.crt` (**không** chép `root.key`) từ USB sang từng điện thoại của tiệm. Tên mục trong Cài đặt có thể khác tuỳ máy.

- **Android:** Cài đặt → Bảo mật → Mã hoá và thông tin xác thực → Cài đặt chứng chỉ → Chứng chỉ CA → chọn `root.crt`.
- **iPhone:** mở file → Cài đặt → Đã tải về hồ sơ → Cài đặt. Sau đó vào Cài đặt chung → Giới thiệu → Cài đặt tin cậy chứng nhận, bật cho chứng chỉ vừa cài.

Mở `https://192.168.1.10` bằng Chrome (Android) hoặc Safari (iPhone), không có cảnh báo là đúng. Đăng nhập, rồi đưa app ra màn hình chính. Điện thoại không dùng cho tiệm nữa thì gỡ chứng chỉ này.

## 6. Kiểm tra

1. `docker compose ps`: `db`, `app`, `caddy`, `backup` đều đang chạy.
2. Trên từng điện thoại, tắt Wi-Fi rồi mở app từ màn hình chính: vẫn bán được. Bật lại, đơn tự gửi lên.
3. Khởi động lại máy chủ, đăng nhập Windows: app tự chạy lại.
4. Sao lưu chạy được: [phần 3](backup-and-restore.md#3-kiểm-tra-và-sao-lưu-thêm) và [khôi phục thử](backup-and-restore.md#4-khôi-phục-thử).

Trước ngày bán thật, làm tiếp [việc cần làm trước ngày bán thật](operations.md#2-trước-ngày-bán-thật).

## 7. Phần chưa kiểm tra thực tế

Bộ này mới chạy thử trên máy lập trình. Chưa kiểm tra tại tiệm: vào app từ điện thoại qua Wi-Fi, quy tắc tường lửa, sao lưu lên R2 thật.
