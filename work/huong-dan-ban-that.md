# Hướng dẫn cài bộ bán thật trên máy tính ở tiệm

Cập nhật: 07/12/2026, giai đoạn 5 (phần A, B). Theo mục 16.3 tài liệu thiết kế.

Hướng dẫn này dành cho người vận hành máy chủ (admin). Bộ thử vẫn chạy như cũ theo [hướng dẫn chạy thử](huong-dan-chay-thu.md); hai bộ dùng tên, cổng, mật khẩu và cơ sở dữ liệu khác nhau.

| | Bộ thử | Bộ thật |
|---|---|---|
| Thư mục | Repo | `C:\app-managers-prod` (ngoài repo) |
| Địa chỉ | `https://LAN_IP:8443` | `https://LAN_IP` |
| Cơ sở dữ liệu | `app_managers_dev`, mở cổng 54321 cho máy này | `app_managers_prod`, không mở cổng |
| Chứng chỉ | Caddy tự cấp, chỉ cho máy thử | Chứng chỉ gốc riêng của tiệm |

**Chưa có:** sao lưu liên tục (mục 16.5, làm sau bằng WAL-G). Trước khi có, sao lưu tay theo phần "Sao lưu tay" ở cuối. Chưa bán thật khi chưa có sao lưu ra ngoài máy (danh sách cuối mục 16.3).

## 1. Chuẩn bị máy (một lần)

1. **IP cố định:** trong trang quản lý bộ phát Wi-Fi, giữ cố định IP cho máy này (DHCP reservation). Nối dây mạng nếu được. Sau khi bán thật **không đổi IP**: điện thoại coi địa chỉ mới là app khác, đơn chờ đồng bộ ở địa chỉ cũ không tự chuyển sang.
2. **Docker Desktop:** Settings → General → bật "Start Docker Desktop when you sign in". Docker chỉ chạy sau khi có người đăng nhập Windows.
3. **Không ngủ:** Settings → System → Power: khi cắm điện, không bao giờ ngủ. Laptop: đóng nắp thì không làm gì.
4. **Cập nhật Windows:** Settings → Windows Update → Advanced options → Active hours trùng giờ bán.
5. **Mạng Wi-Fi của tiệm là mạng riêng:** Settings → Network → Wi-Fi (hoặc Ethernet) → Network profile type: **Private**. Wi-Fi cho khách phải là mạng khác (mạng khách của bộ phát).
6. **Tường lửa:** chỉ cho mở cổng 443 ở mạng riêng. Mở PowerShell bằng quyền Administrator:

   ```powershell
   New-NetFirewallRule -DisplayName "App Managers HTTPS" -Direction Inbound -Protocol TCP -LocalPort 443 -Profile Private -Action Allow
   ```

   Lần đầu Docker mở cổng, Windows có thể hỏi cho phép: chỉ chọn **Private networks**. Không mở cổng trên bộ phát ra Internet.

## 2. Tạo chứng chỉ (một lần, và khi gần hết hạn)

Chạy ở thư mục gốc repo. `RootFolder` nên là USB cất riêng: trong đó có `root.key`, ai có file này giả mạo được app với mọi điện thoại đã cài chứng chỉ gốc.

```powershell
./scripts/new-shop-certificate.ps1 -LanIp 192.168.1.10 -RootFolder E:\shop-root-ca -OutputFolder C:\app-managers-prod\certs
```

- Lần đầu tạo `root.crt` (chứng chỉ gốc, hạn 10 năm) và chứng chỉ máy chủ (hạn 800 ngày). Script in ngày hết hạn: **đặt lịch nhắc trước 30 ngày**.
- Chứng chỉ gốc chỉ ký được cho IP nội bộ (10.x, 172.16–31.x, 192.168.x), không ký được cho tên miền thật.
- Gần hết hạn: chạy lại cùng lệnh, rồi `docker compose restart caddy` ở thư mục bộ thật. Điện thoại không phải cài lại.

## 3. Cài bộ thật (một lần)

1. Tạo thư mục bộ thật và chép file từ repo:

   ```powershell
   New-Item -ItemType Directory -Force C:\app-managers-prod
   Copy-Item deploy\prod\compose.yml, deploy\prod\Caddyfile C:\app-managers-prod\
   Copy-Item deploy\prod\.env.example C:\app-managers-prod\.env
   Copy-Item -Recurse deploy\postgres\initdb C:\app-managers-prod\initdb
   ```

2. Build image ở thư mục gốc repo, đặt thẻ theo ngày:

   ```powershell
   docker build -t app-managers:2026-12-07 .
   ```

3. Sửa `C:\app-managers-prod\.env`: `APP_VERSION=2026-12-07`, `LAN_IP`, hai mật khẩu mới (khác bộ thử). Cất hai mật khẩu ở nơi an toàn ngoài máy.
4. Tạo volume chứa dữ liệu. Volume này Compose không tự tạo và `down -v` không xoá được:

   ```powershell
   docker volume create app-managers-prod-db
   ```

5. Ở `C:\app-managers-prod`, bật cơ sở dữ liệu, chạy migration, khởi tạo tiệm, rồi bật cả bộ:

   ```powershell
   cd C:\app-managers-prod
   docker compose up -d db
   docker compose run --rm migrate
   docker compose run --rm app init
   docker compose up -d
   ```

6. Mở `https://192.168.1.10` trên máy này, đăng nhập bằng chủ tiệm vừa tạo.

## 4. Cài chứng chỉ gốc lên điện thoại bán hàng

Chép `root.crt` từ USB sang điện thoại (Zalo cho chính mình, cáp USB...). Chỉ cài lên điện thoại dùng cho tiệm.

- **Android:** Cài đặt → Bảo mật → Mã hoá và thông tin xác thực → Cài đặt chứng chỉ → Chứng chỉ CA → chọn `root.crt`. Tên mục khác nhau tuỳ hãng; tìm "chứng chỉ CA" trong Cài đặt.
- **iPhone:** mở `root.crt` → Cài đặt → Đã tải về hồ sơ → Cài đặt. Rồi Cài đặt → Cài đặt chung → Giới thiệu → Cài đặt tin cậy chứng nhận → bật cho "App Managers Shop Root".

Rồi mở `https://192.168.1.10` bằng Chrome (Android) hoặc Safari (iPhone): không có cảnh báo bảo mật là đúng. Đưa app ra màn hình chính, rồi thử NT21: tắt Wi-Fi, mở app từ màn hình chính, vẫn bán được.

Bỏ dùng điện thoại nào thì gỡ chứng chỉ gốc khỏi điện thoại đó.

## 5. Xoá dữ liệu thử (một lần, trước ngày bán thật)

Theo mục 4.7 bước 5. Sau khi chủ tiệm đã bán thử, huỷ thử và đối chiếu xong:

1. Trên **mọi** điện thoại và máy tính: chờ hết đơn chờ đồng bộ, rồi đăng xuất. App không cho đăng xuất khi còn đơn chờ, nên đăng xuất được là đã đồng bộ hết.
2. Ở `C:\app-managers-prod`, tắt app để không ai đăng nhập lại giữa chừng, rồi sao lưu (phần 8):

   ```powershell
   docker compose stop app caddy
   ```

3. Chạy lệnh, gõ đúng câu `xoa du lieu thu` khi được hỏi:

   ```powershell
   docker compose run --rm migrate reset-test-data
   docker compose up -d
   ```

Lệnh xoá đơn, thanh toán, giao dịch quỹ, phiếu thu nợ, phiếu kho, biến động kho và đơn chờ xử lý. Số dư ban đầu của quỹ về 0, ngày bắt đầu là hôm nay; hàng theo dõi kho có tồn và giá vốn về 0. Mã đơn, hoá đơn, phiếu bắt đầu lại từ số 1. Giữ thư mục, sản phẩm (cả giá vốn nhập tay của hàng không theo dõi kho), khách, người dùng, thiết bị, hình thức, tài khoản và nhật ký.

Còn người đăng nhập thì lệnh từ chối và in tên người đó. Người đó không đăng xuất được (máy hỏng, mất máy): chủ tiệm khoá rồi mở khoá người đó ở M20, việc này kết thúc mọi phiên của họ. Máy đó có thể còn đơn chờ của lúc bán thử: xoá dữ liệu trang web của app trên máy đó trước khi dùng lại, để đơn thử không gửi lên sau khi đã xoá.

Xong thì làm bước 6 của mục 4.7: đếm tiền và hàng, nhập tồn ban đầu, số dư ban đầu và ngày bắt đầu thật của từng quỹ.

## 6. Cập nhật app

Ngoài giờ bán. Đồng bộ hết đơn chờ trên các điện thoại trước.

```powershell
# Ở thư mục gốc repo
docker build -t app-managers:2026-12-20 .
# Ở C:\app-managers-prod: sao lưu tay (phần 8), sửa APP_VERSION=2026-12-20 trong .env, rồi
docker compose run --rm migrate
docker compose up -d
```

Lỗi thì đặt lại `APP_VERSION` cũ rồi `docker compose up -d`. Migration đã chạy thì phải khôi phục bản sao lưu trước khi về bản cũ.

## 7. Mở tiệm mỗi ngày

Máy khởi động lại ban đêm (cập nhật Windows, cúp điện): đăng nhập Windows, chờ Docker Desktop chạy, mở app trên điện thoại kiểm tra trước giờ bán. Container tự chạy lại sau khi Docker chạy.

## 8. Sao lưu tay (tạm, đến khi có sao lưu liên tục)

```powershell
cd C:\app-managers-prod
$file = "app-managers-$(Get-Date -Format yyyyMMdd-HHmm).dump"
docker compose exec db pg_dump --username=app_managers --format=custom --file=/tmp/$file app_managers_prod
docker compose cp db:/tmp/$file D:\backups\$file
docker compose exec db rm /tmp/$file
```

Không dùng `>` để ghi file: Windows PowerShell 5.1 làm hỏng dữ liệu nhị phân. Chép bản sao lưu ra ngoài máy (USB cất ngoài tiệm); bản sao lưu có dữ liệu khách, không gửi cho người ngoài.

## Chưa kiểm tra

- Bộ thật đã chạy thử trên máy lập trình bằng cổng 9443 và IP 127.0.0.1: migration, `/api/health`, chặn Host lạ, Caddy không tới được cơ sở dữ liệu. Chưa chạy bằng IP Wi-Fi thật, chưa thử từ điện thoại.
- Quy tắc tường lửa và cách Docker Desktop mở cổng trên Windows chưa thử trên máy ở tiệm.
- Chưa thử khôi phục bản sao lưu tay lên máy khác.
