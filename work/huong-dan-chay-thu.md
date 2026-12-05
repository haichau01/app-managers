# Hướng dẫn chạy và thử app

Cập nhật: 05/12/2026, giai đoạn 1, hết bước 4.

Hướng dẫn này chỉ dùng cho **bộ thử** (`app-managers-dev`), không dùng cho máy đang bán thật.

## App hiện làm được gì

App chưa có màn hình bán hàng (bước 5 mới làm vỏ React). Những thứ thử được:

| Thử | Kết quả đúng |
|---|---|
| Mở trang chủ | Hiện "Quản lý rửa xe – Ứng dụng đang được xây dựng" |
| Gọi `/api/health` | Trả `Healthy`, mã 200 |
| Lệnh `migrate` | Tạo hoặc cập nhật 21 bảng; chạy lại nhiều lần không lỗi |
| Lệnh `init` | Tạo tiệm, chủ tiệm đầu tiên, nạp dữ liệu ban đầu (mục 9.5); lần hai bị từ chối |
| Bộ test tự động | Tất cả qua |

## Cần có trước

- Docker Desktop đang chạy (biểu tượng cá voi không còn quay).
- .NET SDK 10.0.404 và Node.js, nếu muốn chạy test hoặc chạy không qua Docker.
- File `.env` ở thư mục gốc. Lần đầu: chép `.env.example` thành `.env`, rồi đặt:
  - `POSTGRES_PASSWORD`: mật khẩu chủ cơ sở dữ liệu thử.
  - `APP_DB_PASSWORD`: mật khẩu tài khoản app, khác mật khẩu trên, chỉ chữ và số.
  - `LAN_IP`: IP của máy trong Wi-Fi (xem bằng `ipconfig`), để thử trên điện thoại.

Mọi lệnh dưới đây chạy ở thư mục gốc repo.

## Cách 1: chạy cả bộ bằng Docker (giống máy thật nhất)

1. Cập nhật cấu trúc cơ sở dữ liệu (lần đầu và mỗi khi có migration mới):

   ```powershell
   docker compose run --rm --build migrate
   ```

2. Bật app, cơ sở dữ liệu và Caddy (HTTPS):

   ```powershell
   docker compose up -d --build
   ```

3. Khởi tạo tiệm, **chỉ một lần** khi cơ sở dữ liệu còn trống:

   ```powershell
   docker compose run --rm --build app init
   ```

   Lệnh hỏi tên tiệm, tên đăng nhập, họ tên chủ tiệm, mật khẩu (gõ không hiện chữ). Nếu đã khởi tạo rồi, lệnh báo từ chối: đó là đúng.

4. Mở trình duyệt:
   - Trang chủ: https://localhost:8443
   - Kiểm tra máy chủ: https://localhost:8443/api/health

   Trình duyệt báo "kết nối không riêng tư" vì chứng chỉ do Caddy tự cấp. Trên máy thử, bấm "Nâng cao" rồi "Tiếp tục", hoặc cài chứng chỉ gốc (xem phần Điện thoại).

5. Dừng khi thử xong (dữ liệu vẫn giữ):

   ```powershell
   docker compose stop
   ```

Xem log khi có lỗi: `docker compose logs app --tail 100`.

## Cách 2: chạy backend và React trên máy (để sửa code)

Cơ sở dữ liệu vẫn chạy trong Docker.

1. Bật cơ sở dữ liệu: `docker compose up -d db`
2. Lần đầu, đặt chuỗi kết nối (thay `...` bằng `APP_DB_PASSWORD` trong `.env`):

   ```powershell
   dotnet user-secrets set "ConnectionStrings:App" "Host=127.0.0.1;Port=54321;Database=app_managers_dev;Username=app_managers_app;Password=..." --project backend/src/AppManagers.Host
   ```

3. Chạy backend: `dotnet run --project backend/src/AppManagers.Host`. Thử http://localhost:5054/api/health
4. Mở cửa sổ khác. Lần đầu cài gói: `npm ci --prefix frontend`. Rồi chạy React: `npm run dev --prefix frontend`. Mở http://localhost:5173 (React tự chuyển `/api` sang backend).

Dừng: bấm `Ctrl+C` ở từng cửa sổ.

## Thử trên điện thoại

1. Điện thoại và máy cùng Wi-Fi. `LAN_IP` trong `.env` đúng IP của máy.
2. Lấy chứng chỉ gốc của bộ thử:

   ```powershell
   docker compose exec caddy cat /data/caddy/pki/authorities/local/root.crt > caddy-root.crt
   ```

   Chuyển file sang điện thoại và cài. **Chỉ cài lên điện thoại dùng để thử, không cài lên điện thoại bán hàng.** Không commit file này.
3. Mở `https://LAN_IP:8443` trên điện thoại.

Nếu không vào được: kiểm tra tường lửa Windows cho cổng 8443 (chỉ mở cho mạng tin cậy, không mở cho Wi-Fi khách).

## Chạy test tự động

Docker Desktop phải đang chạy (test tự tạo cơ sở dữ liệu riêng rồi xoá, không đụng bộ thử).

| Việc | Lệnh |
|---|---|
| Test backend | `dotnet test --solution AppManagers.slnx` |
| Một lớp test | `dotnet test --solution AppManagers.slnx --filter-class "*ShopInitializerTests"` |
| Kiểm tra React | `npm run lint --prefix frontend`, `npm test --prefix frontend`, `npm run build --prefix frontend` |

Test bị dừng giữa chừng: xoá tay container `postgres:17-trixie` có nhãn `org.testcontainers`.

## Xem dữ liệu trong cơ sở dữ liệu thử

```powershell
docker compose exec db psql -U app_managers -d app_managers_dev
```

Vài câu thử: `\dt` (danh sách bảng), `SELECT * FROM users;`, `SELECT * FROM counters;`. Gõ `\q` để thoát.

## Lỗi hay gặp

| Hiện tượng | Cách xử lý |
|---|---|
| `Chép .env.example thành .env...` | Chưa có `.env` hoặc còn để trống mật khẩu |
| Lệnh docker đứng yên, không trả lời | Docker Desktop chưa chạy xong, đợi rồi chạy lại |
| Trang báo 400 Bad Request | Địa chỉ mở không phải `localhost` hay `LAN_IP` trong `.env` |
| Cổng 54321 hoặc 8443 đã bị dùng | Tắt chương trình khác đang dùng cổng đó |
| App lỗi khi mở sau khi có code mới | Chạy lại bước `migrate` với `--build` |

## Không được làm

- Không chạy `docker compose down -v`, `docker volume rm` hay `docker volume prune`: mất hết dữ liệu thử. Muốn làm lại từ đầu thì hỏi trước.
- Không trỏ các lệnh trên vào cơ sở dữ liệu đang bán thật.
