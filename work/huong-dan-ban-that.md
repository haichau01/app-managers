# Hướng dẫn cài bộ bán thật trên máy tính ở tiệm

Cập nhật: 07/12/2026, giai đoạn 5 (phần A, B, C). Theo mục 11.4, 16.3, 16.5 tài liệu thiết kế.

Hướng dẫn này dành cho người vận hành máy chủ (admin). Bộ thử vẫn chạy như cũ theo [hướng dẫn chạy thử](huong-dan-chay-thu.md); hai bộ dùng tên, cổng, mật khẩu và cơ sở dữ liệu khác nhau.

| | Bộ thử | Bộ thật |
|---|---|---|
| Thư mục | Repo | `C:\app-managers-prod` (ngoài repo) |
| Địa chỉ | `https://LAN_IP:8443` | `https://LAN_IP` |
| Cơ sở dữ liệu | `app_managers_dev`, mở cổng 54321 cho máy này | `app_managers_prod`, không mở cổng |
| Chứng chỉ | Caddy tự cấp, chỉ cho máy thử | Chứng chỉ gốc riêng của tiệm |
| Sao lưu | Không | Liên tục lên Cloudflare R2, mã hoá |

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

## 2. Chuẩn bị sao lưu (một lần)

Sao lưu theo mục 11.4: PostgreSQL gửi từng thay đổi lên Cloudflare R2 chậm nhất 2 phút một lần khi có dữ liệu mới, thêm một bản đầy đủ mỗi đêm sau 2 giờ sáng. Giữ 30 bản đầy đủ gần nhất và mọi thay đổi từ bản cũ nhất, nên khôi phục được về bất kỳ thời điểm nào trong 30 ngày. Mọi bản được mã hoá trước khi rời máy.

**Cloudflare R2** (nơi lưu bản sao lưu):

1. Tạo tài khoản ở cloudflare.com, mở mục **R2 Object Storage**. Cloudflare đòi thêm thẻ thanh toán để bật R2 dù dùng trong mức miễn phí. Lúc viết, mức miễn phí là 10 GB mỗi tháng, đủ cho tiệm nhỏ nhiều năm; kiểm tra lại bảng giá khi đăng ký.
2. **Create bucket**, tên ví dụ `app-managers-backup`.
3. **Manage R2 API Tokens → Create API token**: quyền **Object Read & Write**, chỉ áp dụng cho bucket vừa tạo. Ghi lại *Access Key ID*, *Secret Access Key* và địa chỉ *S3 endpoint* dạng `https://<ACCOUNT_ID>.r2.cloudflarestorage.com`. Secret chỉ hiện một lần.
4. Tạo thêm một token chỉ có quyền **Object Read only** cho cùng bucket. Token này chỉ dùng khi khôi phục thử ở phần 7, không để trên máy chủ.
5. **Chống xoá bản sao lưu:** vào bucket → **Settings → Bucket lock rules → Add rule**: prefix `tiem/`, giữ **25 ngày**. Máy chủ bị mã độc tống tiền thì kẻ tấn công có khoá ở bước 3 nhưng vẫn không xoá được bản trong 25 ngày gần nhất. Đặt 25 ngày, không đặt 30: mỗi đêm app tự xoá bản đầy đủ thứ 31 cùng các thay đổi đi kèm, và những thay đổi này chỉ khoảng 29–30 ngày tuổi; khoá 30 ngày sẽ làm việc dọn bản cũ lỗi. Tên mục trên Cloudflare có thể khác khi bạn làm; tìm "Bucket lock" trong trang bucket.

**Khoá mã hoá:** tạo một lần, chạy trong Git Bash:

```bash
openssl rand -hex 32
```

Chép 64 ký tự ra **hai nơi ngoài máy chủ** (giấy cất két và trình quản lý mật khẩu). Mất khoá thì không khôi phục được; ai có khoá và quyền vào R2 thì đọc được dữ liệu khách.

**Báo lỗi sao lưu** (healthchecks.io, gói miễn phí):

1. Tạo tài khoản, thêm hai check:
   - `WAL`: Period 5 phút, Grace 10 phút. Báo khi gửi thay đổi lỗi, hoặc 15 phút không nhận tin (máy tắt, mất Internet).
   - `Ban day du`: Period 1 ngày, Grace 3 giờ. Báo khi bản đầy đủ mỗi đêm lỗi hoặc không chạy.
2. Mục Integrations: thêm email (và Telegram nếu muốn) của người vận hành. Chép địa chỉ ping của từng check.

## 3. Tạo chứng chỉ (một lần, và khi gần hết hạn)

Chạy ở thư mục gốc repo. `RootFolder` nên là USB cất riêng: trong đó có `root.key`, ai có file này giả mạo được app với mọi điện thoại đã cài chứng chỉ gốc.

```powershell
./scripts/new-shop-certificate.ps1 -LanIp 192.168.1.10 -RootFolder E:\shop-root-ca -OutputFolder C:\app-managers-prod\certs
```

- Lần đầu tạo `root.crt` (chứng chỉ gốc, hạn 10 năm) và chứng chỉ máy chủ (hạn 800 ngày). Script in ngày hết hạn: **đặt lịch nhắc trước 30 ngày**.
- Chứng chỉ gốc chỉ ký được cho IP nội bộ (10.x, 172.16–31.x, 192.168.x), không ký được cho tên miền thật.
- Gần hết hạn: chạy lại cùng lệnh, rồi `docker compose restart caddy` ở thư mục bộ thật. Điện thoại không phải cài lại.

## 4. Cài bộ thật (một lần)

1. Tạo thư mục bộ thật và chép file từ repo:

   ```powershell
   New-Item -ItemType Directory -Force C:\app-managers-prod
   Copy-Item deploy\prod\compose.yml, deploy\prod\Caddyfile C:\app-managers-prod\
   Copy-Item deploy\prod\.env.example C:\app-managers-prod\.env
   Copy-Item -Recurse deploy\postgres\initdb C:\app-managers-prod\initdb
   ```

2. Build hai image ở thư mục gốc repo, cùng thẻ theo ngày:

   ```powershell
   docker build -t app-managers:2026-12-07 .
   docker build -t app-managers-db:2026-12-07 deploy/postgres
   ```

3. Sửa `C:\app-managers-prod\.env`: `APP_VERSION=2026-12-07`, `LAN_IP`, hai mật khẩu mới (khác bộ thử), các giá trị R2, khoá mã hoá và hai địa chỉ ping ở phần 2. `WALG_S3_PREFIX` là `s3://<tên bucket>/tiem`. Cất một bản `.env` và thư mục `certs` ở nơi an toàn ngoài máy (USB cất riêng cùng chứng chỉ gốc): máy chủ hỏng thì cần chúng để khôi phục (phần 8).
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
7. Kiểm tra sao lưu: `docker compose logs backup` có dòng "Sao lưu đầy đủ xong" (sau 2 giờ sáng thì làm ngay; trước 2 giờ thì chờ tới 2 giờ). Trang healthchecks.io hiện hai check màu xanh. Trên Cloudflare, bucket có thư mục `tiem`.

## 5. Cài chứng chỉ gốc lên điện thoại bán hàng

Chép `root.crt` từ USB sang điện thoại (Zalo cho chính mình, cáp USB...). Chỉ cài lên điện thoại dùng cho tiệm.

- **Android:** Cài đặt → Bảo mật → Mã hoá và thông tin xác thực → Cài đặt chứng chỉ → Chứng chỉ CA → chọn `root.crt`. Tên mục khác nhau tuỳ hãng; tìm "chứng chỉ CA" trong Cài đặt.
- **iPhone:** mở `root.crt` → Cài đặt → Đã tải về hồ sơ → Cài đặt. Rồi Cài đặt → Cài đặt chung → Giới thiệu → Cài đặt tin cậy chứng nhận → bật cho "App Managers Shop Root".

Rồi mở `https://192.168.1.10` bằng Chrome (Android) hoặc Safari (iPhone): không có cảnh báo bảo mật là đúng. Đưa app ra màn hình chính, rồi thử NT21: tắt Wi-Fi, mở app từ màn hình chính, vẫn bán được.

Bỏ dùng điện thoại nào thì gỡ chứng chỉ gốc khỏi điện thoại đó.

## 6. Xoá dữ liệu thử (một lần, trước ngày bán thật)

Theo mục 4.7 bước 5. Sau khi chủ tiệm đã bán thử, huỷ thử và đối chiếu xong:

1. Trên **mọi** điện thoại và máy tính: chờ hết đơn chờ đồng bộ, rồi đăng xuất. App không cho đăng xuất khi còn đơn chờ, nên đăng xuất được là đã đồng bộ hết.
2. Ở `C:\app-managers-prod`, tắt app để không ai đăng nhập lại giữa chừng, rồi sao lưu tay (phần 11):

   ```powershell
   docker compose stop app caddy
   ```

3. Chạy lệnh. Lệnh in tên tiệm, tên cơ sở dữ liệu và số dòng sẽ xoá: xem đúng là tiệm mình và số hoá đơn (`orders`) đúng là của lúc bán thử, rồi gõ tên cơ sở dữ liệu `app_managers_prod` khi được hỏi:

   ```powershell
   docker compose run --rm migrate reset-test-data
   docker compose up -d
   ```

Lệnh xoá đơn, thanh toán, giao dịch quỹ, phiếu thu nợ, phiếu kho, biến động kho và đơn chờ xử lý. Số dư ban đầu của quỹ về 0, ngày bắt đầu là hôm nay; hàng theo dõi kho có tồn và giá vốn về 0. Mã đơn, hoá đơn, phiếu bắt đầu lại từ số 1. Giữ thư mục, sản phẩm (cả giá vốn nhập tay của hàng không theo dõi kho), khách, người dùng, thiết bị, hình thức, tài khoản và nhật ký.

Còn người đăng nhập thì lệnh từ chối và in tên người đó. Người đó không đăng xuất được (máy hỏng, mất máy): chủ tiệm khoá rồi mở khoá người đó ở M20, việc này kết thúc mọi phiên của họ.

Một máy vẫn có thể còn đơn chờ của lúc bán thử dù không còn ai đăng nhập: người khác đã đăng nhập trên máy đó, người bán bị khoá, đổi mật khẩu, hay bỏ máy quá 30 ngày. Đơn đó gửi lên sau khi xoá thì **không thành hoá đơn**, mà vào Chờ xử lý (M25) với lý do "Giờ bán trước lần xoá dữ liệu thử". Chủ tiệm chọn **Bỏ** cho các đơn này.

Xong thì làm bước 6 của mục 4.7: đếm tiền và hàng, nhập tồn ban đầu, số dư ban đầu và ngày bắt đầu thật của từng quỹ.

## 7. Khôi phục thử lên máy khác (trước ngày bán thật, rồi 6 tháng một lần)

Danh sách cuối mục 16.3 và mục 16.6. Làm trên một máy khác có Docker Desktop, **không** dùng `docker compose` ở đây: bộ đầy đủ sẽ gửi bản sao lưu của máy thử đè lên R2 của tiệm.

1. Chép repo và file `.env` của bộ thật sang máy đó (USB; xoá `.env` khỏi máy đó khi xong). Trong bản `.env` trên máy đó, thay `AWS_ACCESS_KEY_ID` và `AWS_SECRET_ACCESS_KEY` bằng token chỉ đọc ở phần 2, bước 4: lỡ chạy nhầm lệnh cũng không ghi được gì lên R2. Build image cơ sở dữ liệu cùng thẻ:

   ```powershell
   docker build -t app-managers-db:2026-12-07 deploy/postgres
   ```

2. Ở thư mục có `.env`, tải bản sao lưu mới nhất vào một volume mới, rồi chạy PostgreSQL trên volume đó (chỉ đọc từ R2, không gửi gì lên):

   ```powershell
   $walg = @('--env-file', '.env', '-e', 'AWS_REGION=auto', '-e', 'AWS_S3_FORCE_PATH_STYLE=true', '-e', 'WALG_LIBSODIUM_KEY_TRANSFORM=hex')
   docker volume create restore-check-db
   docker run --rm -it @walg -v restore-check-db:/var/lib/postgresql/data app-managers-db:2026-12-07 restore-backup
   docker run -d --name restore-check @walg -v restore-check-db:/var/lib/postgresql/data app-managers-db:2026-12-07
   ```

3. Chờ khoảng một phút, rồi xem 5 hoá đơn mới nhất, so với app đang bán:

   ```powershell
   docker exec restore-check psql -U app_managers -d app_managers_prod -c "SELECT invoice_code, completed_at FROM orders WHERE invoice_code IS NOT NULL ORDER BY id DESC LIMIT 5"
   ```

4. Dọn: `docker rm -f restore-check`, rồi xoá volume `restore-check-db` trong Docker Desktop (mục Volumes).

Muốn về một thời điểm cụ thể, thêm thời điểm sau `restore-backup`, ví dụ `restore-backup "2026-12-20 15:30:00+07"`.

## 8. Khi máy chủ hỏng hẳn (trường hợp 35)

Điện thoại vẫn bán ngoại tuyến, không xoá app. Trên máy mới (hoặc máy cũ đã sửa, ổ mới):

1. Làm phần 1, chép thư mục `C:\app-managers-prod` (từ bản cất ngoài máy) hoặc làm lại bước 1–3 phần 4 với cùng `.env`, cùng chứng chỉ. Đặt máy mới đúng IP cũ.
2. Tạo volume và khôi phục, rồi bật cả bộ. Lần bật đầu PostgreSQL tự lấy hết thay đổi trên R2 rồi tiếp tục sao lưu như cũ:

   ```powershell
   cd C:\app-managers-prod
   $walg = @('--env-file', '.env', '-e', 'AWS_REGION=auto', '-e', 'AWS_S3_FORCE_PATH_STYLE=true', '-e', 'WALG_LIBSODIUM_KEY_TRANSFORM=hex')
   docker volume create app-managers-prod-db
   docker run --rm -it @walg -v app-managers-prod-db:/var/lib/postgresql/data app-managers-db:2026-12-07 restore-backup
   docker compose up -d
   ```

3. Các điện thoại mở app, đơn chờ tự gửi lên. Đơn trong khoảng dữ liệu bị mất (tối đa vài phút trước khi hỏng) xử lý theo trường hợp 28.

Máy cũ còn chạy mà cơ sở dữ liệu hỏng: không xoá volume cũ. Khôi phục vào volume tên khác, sửa `name:` ở cuối `compose.yml` sang tên đó, rồi `docker compose up -d`.

## 9. Cập nhật app

Ngoài giờ bán. Đồng bộ hết đơn chờ trên các điện thoại trước.

```powershell
# Ở thư mục gốc repo
docker build -t app-managers:2026-12-20 .
docker build -t app-managers-db:2026-12-20 deploy/postgres
# Ở C:\app-managers-prod: sao lưu tay (phần 11), sửa APP_VERSION=2026-12-20 trong .env, rồi
docker compose run --rm migrate
docker compose up -d
```

Có thay đổi ở `deploy/prod` thì chép lại `compose.yml`, `Caddyfile` và thêm biến mới từ `.env.example` vào `.env` trước khi chạy.

Lỗi thì đặt lại `APP_VERSION` cũ rồi `docker compose up -d`. Migration đã chạy thì phải khôi phục bản sao lưu trước khi về bản cũ.

## 10. Hằng ngày

- Mở tiệm: máy khởi động lại ban đêm (cập nhật Windows, cúp điện) thì đăng nhập Windows, chờ Docker Desktop chạy, mở app trên điện thoại kiểm tra trước giờ bán. Container tự chạy lại sau khi Docker chạy.
- Xem email cảnh báo của healthchecks.io (mục 16.6). Có cảnh báo: `docker compose logs --tail 50 db backup` ở `C:\app-managers-prod`; thường là mất Internet, có mạng lại thì tự gửi bù.

## 11. Sao lưu tay (thêm một bản trước khi cập nhật hay xoá dữ liệu thử)

Cắm USB trước. Ví dụ dưới đây USB là ổ `E:`, sửa theo ổ của bạn:

```powershell
cd C:\app-managers-prod
$file = "app-managers-$(Get-Date -Format yyyyMMdd-HHmm).dump"
docker compose exec db pg_dump --username=app_managers --format=custom --file=/tmp/$file app_managers_prod
docker compose cp db:/tmp/$file E:\$file
docker compose exec db rm /tmp/$file
```

Không dùng `>` để ghi file: Windows PowerShell 5.1 làm hỏng dữ liệu nhị phân. Bản này **không mã hoá** và có dữ liệu khách: ghi thẳng ra USB, không để lại trên máy chủ, cất USB ngoài tiệm, không gửi cho người ngoài.

## Chưa kiểm tra

- Bộ thật đã chạy thử trên máy lập trình bằng cổng 9443 và IP 127.0.0.1: migration, `/api/health`, chặn Host lạ, Caddy không tới được cơ sở dữ liệu. Chưa chạy bằng IP Wi-Fi thật, chưa thử từ điện thoại.
- Sao lưu đã thử trên máy lập trình với kho giả lập S3 (S3Mock) thay cho R2: bản đầy đủ, gửi WAL, khôi phục bản mới nhất và về một thời điểm, báo lỗi khi kho hỏng rồi tự hết lỗi, không tải được khi thiếu khoá. **Chưa thử với R2 thật** và healthchecks.io thật.
- Quy tắc tường lửa và cách Docker Desktop mở cổng trên Windows chưa thử trên máy ở tiệm.
- Chưa khôi phục thử lên một máy khác thật (phần 7).
- Bucket lock 25 ngày (phần 2) chưa thử trên R2 thật: sau khi bật, đợi qua đêm thứ 31 xem `docker compose logs backup` có "Sao lưu đầy đủ xong" (việc dọn bản cũ không bị khoá chặn).
