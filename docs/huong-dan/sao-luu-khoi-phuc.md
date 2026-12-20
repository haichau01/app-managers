# Sao lưu và khôi phục

Dành cho người quản trị bộ thật, cả trên VPS và trên máy tại tiệm.

Lệnh chạy ở **thư mục bộ thật**: `~/app-managers-prod` trên VPS, `C:\app-managers-prod` trên máy tại tiệm. Thay `2026-12-20` bằng giá trị `APP_VERSION` trong `.env` của bạn.

## 1. Có những lớp sao lưu nào

| Lớp | Cách chạy | Mất tối đa |
|---|---|---|
| Tự động lên Cloudflare R2 | Gửi thay đổi mới khoảng 2 phút một lần, thêm một bản đầy đủ sau 2 giờ sáng. Giữ 30 bản đầy đủ, khôi phục được về bất kỳ lúc nào trong khoảng đó | Vài phút |
| File tải từ app | Cấp cao nhất tự tải ở mục **Sao lưu dữ liệu**. App nhắc khi quá 7 ngày chưa tải | Từ lần tải gần nhất |

Lớp tự động là chính. File tải từ app dùng khi lớp chính hỏng, hoặc khi chuyển máy chủ. Cả hai đều được mã hoá.

**Cất ngoài máy chủ** (giấy cất két và trình quản lý mật khẩu): file `.env`, khoá `WALG_LIBSODIUM_KEY`, mật khẩu của file tải từ app. Mất khoá thì không ai khôi phục được.

## 2. Bật sao lưu tự động

Làm một lần, trước khi cài bộ thật. Kết quả là các giá trị để điền vào `.env`.

### Cloudflare R2

1. Tạo tài khoản ở cloudflare.com, mở **R2 Object Storage**. Cloudflare yêu cầu thẻ thanh toán kể cả khi dùng trong mức miễn phí; xem bảng giá lúc đăng ký.
2. **Create bucket**, ví dụ tên `app-managers-backup`.
3. **Manage R2 API Tokens → Create API token**, quyền **Object Read & Write**, chỉ cho bucket vừa tạo. Ghi lại ba giá trị; Secret chỉ hiện một lần.
4. Tạo token thứ hai, quyền **Object Read only**. Token này chỉ để khôi phục thử, cất ngoài máy chủ.
5. Chống xoá: vào bucket, **Settings → Bucket lock rules → Add rule**. Prefix là thư mục sao lưu (`vps/` hoặc `tiem/`), giữ **25 ngày**. Kẻ xấu chiếm được máy chủ cũng không xoá được các bản gần đây. Không đặt từ 30 ngày trở lên, vì app sẽ không dọn được bản cũ.

### Khoá mã hoá

Chạy trên VPS, hoặc trong Git Bash trên Windows, rồi cất kết quả ở hai nơi ngoài máy chủ:

```bash
openssl rand -hex 32
```

### Báo lỗi qua email

Tạo tài khoản ở healthchecks.io, thêm hai check, rồi thêm email người quản trị ở mục **Integrations**:

| Check | Period | Grace | Báo khi |
|---|---|---|---|
| `WAL` | 5 phút | 10 phút | Không gửi được thay đổi, máy tắt hoặc mất Internet |
| `Ban day du` | 1 ngày | 3 giờ | Bản đầy đủ mỗi đêm lỗi hoặc không chạy |

### Giá trị điền vào `.env`

| Biến | Giá trị |
|---|---|
| `WALG_S3_PREFIX` | `s3://<tên bucket>/vps` cho VPS, `s3://<tên bucket>/tiem` cho máy tại tiệm |
| `AWS_ENDPOINT` | `https://<ACCOUNT_ID>.r2.cloudflarestorage.com` |
| `AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY` | Token đọc và ghi ở bước 3 |
| `WALG_LIBSODIUM_KEY` | Khoá mã hoá |
| `HEALTHCHECK_WAL_URL`, `HEALTHCHECK_BACKUP_URL` | Địa chỉ ping của từng check |

> **Mỗi cơ sở dữ liệu một thư mục riêng trên R2.** Tạo cơ sở dữ liệu mới (chạy `up -d db` trên volume trống) mà dùng lại thư mục cũ thì bản sao lưu cũ **bị ghi đè, không báo lỗi**. Khi đó đổi `WALG_S3_PREFIX` sang thư mục mới, ví dụ `vps-2`, và thêm Bucket lock cho thư mục đó. Khôi phục từ R2 bằng `restore-backup` (phần 4 đến 6) thì giữ nguyên thư mục.

## 3. Kiểm tra và sao lưu thêm

Xem sao lưu có chạy không: hai check ở healthchecks.io màu xanh, và log có "Sao lưu đầy đủ xong".

```bash
docker compose logs --tail 50 backup
```

Làm thêm một bản đầy đủ, trước khi cập nhật hay xoá dữ liệu thử:

```bash
docker compose exec backup wal-g backup-push /var/lib/postgresql/data
```

**Tải file từ app:** đăng nhập bằng tài khoản cấp cao nhất trên máy tính, mở **Sao lưu dữ liệu**, chọn **Cả hai**, đặt mật khẩu cho file (từ 12 ký tự) rồi bấm **Tải bản sao lưu**. Tải mỗi tuần và sau mỗi lần cập nhật app: file chỉ nạp được vào app cùng phiên bản cấu trúc dữ liệu. File có thông tin khách và ảnh CCCD, không gửi cho người ngoài.

## 4. Khôi phục thử

Làm trước ngày bán thật, rồi 6 tháng một lần. Dùng **một máy khác** có Docker.

1. Chép repo và file `.env` của bộ thật sang máy đó. Trong bản `.env` này, thay `AWS_ACCESS_KEY_ID` và `AWS_SECRET_ACCESS_KEY` bằng token **chỉ đọc**, để có chạy nhầm cũng không ghi được gì lên R2.
2. Ở thư mục gốc repo, tạo image: `docker build -t app-managers-db:2026-12-20 deploy/postgres`.
3. Ở thư mục có `.env`, tải bản sao lưu và chạy. Không dùng `docker compose` ở bước này.

   Trên Linux, hoặc Git Bash (chạy thêm `export MSYS_NO_PATHCONV=1` trước):

   ```bash
   WALG="--env-file .env -e AWS_REGION=auto -e AWS_S3_FORCE_PATH_STYLE=true -e WALG_LIBSODIUM_KEY_TRANSFORM=hex"
   docker volume create restore-check-db
   docker run --rm $WALG -v restore-check-db:/var/lib/postgresql/data app-managers-db:2026-12-20 restore-backup
   docker run -d --name restore-check $WALG -v restore-check-db:/var/lib/postgresql/data app-managers-db:2026-12-20
   ```

   Trên Windows PowerShell:

   ```powershell
   $walg = @('--env-file', '.env', '-e', 'AWS_REGION=auto', '-e', 'AWS_S3_FORCE_PATH_STYLE=true', '-e', 'WALG_LIBSODIUM_KEY_TRANSFORM=hex')
   docker volume create restore-check-db
   docker run --rm @walg -v restore-check-db:/var/lib/postgresql/data app-managers-db:2026-12-20 restore-backup
   docker run -d --name restore-check @walg -v restore-check-db:/var/lib/postgresql/data app-managers-db:2026-12-20
   ```

4. Chờ khoảng một phút, xem 5 hoá đơn mới nhất và so với app đang bán:

   ```bash
   docker exec restore-check psql -U app_managers -d app_managers_prod -c "SELECT invoice_code, completed_at FROM orders WHERE invoice_code IS NOT NULL ORDER BY id DESC LIMIT 5"
   ```

5. Dọn: `docker rm -f restore-check`, `docker volume rm restore-check-db`, rồi xoá `.env` khỏi máy đó.

## 5. Máy chủ hỏng hẳn

Báo mọi người cứ bán ngoại tuyến và **không xoá app** trên điện thoại: đơn chưa gửi nằm trong đó.

1. Chuẩn bị máy mới theo hướng dẫn cài đặt, dừng **trước** bước tạo volume. Dùng lại đúng `.env` cũ. Máy tại tiệm: đặt đúng IP cũ và chép lại thư mục `certs`. VPS đổi IP mà không dùng tên miền: điện thoại coi là app khác, xem [đổi địa chỉ](cai-dat-vps.md#8-đổi-địa-chỉ).
2. Tạo volume `app-managers-prod-db` và khôi phục. Đặt biến `WALG` (hoặc `$walg`) như phần 4, rồi chạy trên Linux:

   ```bash
   docker volume create app-managers-prod-db
   docker run --rm $WALG -v app-managers-prod-db:/var/lib/postgresql/data app-managers-db:2026-12-20 restore-backup
   docker compose up -d
   ```

   Trên PowerShell, thay `$WALG` bằng `@walg`. Không chạy `migrate` hay `init`.

3. Đăng nhập, so số hoá đơn mới nhất và số dư quỹ. Các điện thoại mở app, đơn chờ tự gửi lên.

## 6. Dữ liệu hỏng, hoặc cần quay về một thời điểm

Ví dụ: cập nhật bị lỗi, hoặc xoá nhầm. Mọi thứ ghi **sau** thời điểm chọn sẽ không còn, nên ghi lại các đơn đó trước.

1. `docker compose down` (không thêm `-v`). **Giữ volume cũ.**
2. Khôi phục vào volume **tên mới**, kèm thời điểm. Đặt `WALG` như phần 4:

   ```bash
   docker volume create app-managers-prod-db-2
   docker run --rm $WALG -v app-managers-prod-db-2:/var/lib/postgresql/data app-managers-db:2026-12-20 restore-backup "2026-12-20 15:30:00+07"
   ```

3. Trong `compose.yml`, ở cuối file, sửa `name: app-managers-prod-db` thành `name: app-managers-prod-db-2`.
4. Quay về trước một lần cập nhật thì đặt lại `APP_VERSION` cũ trong `.env`. Rồi `docker compose up -d`.
5. Kiểm tra số liệu. Chỉ xoá volume cũ khi chắc chắn không cần nữa.

Lần sau chép `compose.yml` mới từ repo, nhớ giữ tên volume này.

## 7. Nạp file đã tải từ app

### Vào app đang chạy

Dùng khi hệ thống đã khôi phục nhưng còn thiếu dữ liệu mà file có. Làm ngoài giờ bán, **trước khi ghi đơn hay phiếu mới**.

Đăng nhập cấp cao nhất, mở **Sao lưu dữ liệu → Nạp từ file**, chọn file rồi bấm **Kiểm tra file**. Bước này chưa đổi dữ liệu. App chỉ cho nạp phần có kết quả "File mới hơn". Hai bên đều có phần riêng thì app từ chối; phải đối chiếu và nhập tay.

### Vào máy chủ mới, hoặc chuyển từ máy tại tiệm sang VPS

1. Chuyển máy chủ thì trước hết cho mọi điện thoại đồng bộ hết và đăng xuất, tải file **Cả hai** từ app cũ, rồi dừng app cũ và không bật lại.
2. Cài máy mới theo hướng dẫn, cùng `APP_VERSION` với app cũ, `WALG_S3_PREFIX` là **thư mục mới**. Làm tới hết lệnh `migrate`; **không** chạy `init` hay `create-super-admin`.
3. Chép file vào một thư mục trên máy chủ mới rồi nạp. Lệnh hỏi mật khẩu file:

   ```bash
   docker compose run --rm -v "$HOME/restore:/backup:ro" app import-backup all /backup/ca-hai-2026-12-20.gpg
   docker compose up -d
   ```

   Windows: thay `$HOME/restore` bằng đường dẫn như `C:\restore`. File chỉ có một phần thì thay `all` bằng `car-wash` hoặc `rental`.

4. Đăng nhập bằng tài khoản cũ. So số hoá đơn, doanh thu và số dư từng quỹ giữa hai nơi; phải khớp hết mới bán tiếp.

## 8. Bản sao rời không qua R2 (không bắt buộc)

Dùng khi muốn giữ thêm một bản trên USB. Bản này **không mã hoá** và có thông tin khách.

Tạo bản (PowerShell, USB là ổ `E:`; trên VPS thay đường dẫn tương ứng):

```powershell
docker compose exec db pg_dump --username=app_managers --format=custom --file=/tmp/shop.dump app_managers_prod
docker compose cp db:/tmp/shop.dump E:\shop-2026-12-20.dump
docker compose exec db rm /tmp/shop.dump
```

Khôi phục:

1. `docker compose down`. Tạo volume tên mới và sửa tên trong `compose.yml` như phần 6, bước 2 và 3, nhưng **không** chạy `restore-backup`.
2. Trong `.env`, đổi `WALG_S3_PREFIX` sang **thư mục mới**. `APP_VERSION` là bản đang dùng lúc tạo file, hoặc mới hơn.
3. Chạy, và chỉ tiếp tục khi `pg_restore` không báo lỗi:

   ```powershell
   docker compose up -d --wait db
   docker compose cp E:\shop-2026-12-20.dump db:/tmp/shop.dump
   docker compose exec db pg_restore --username=app_managers --dbname=app_managers_prod --exit-on-error --single-transaction /tmp/shop.dump
   docker compose exec db rm /tmp/shop.dump
   docker compose run --rm migrate
   docker compose up -d
   ```

## 9. Phần chưa kiểm tra thực tế

Các lệnh sao lưu và khôi phục (phần 4, 8) đã thử với kho giả lập S3, chưa thử với Cloudflare R2, healthchecks.io và Bucket lock thật. Lệnh nạp vào máy chủ mới (phần 7) đã thử với image, chưa thử đúng dòng lệnh `docker compose` ở trên. Vì vậy phải làm phần 4 trước ngày bán thật. Sau 31 đêm, xem log `backup` còn báo "Sao lưu đầy đủ xong", để chắc việc dọn bản cũ không bị Bucket lock chặn.
