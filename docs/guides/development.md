# Chạy thử và phát triển

Dành cho người muốn xem thử app hoặc sửa code. Chỉ dùng cho **bộ thử** (`app-managers-dev`), không dùng cho dữ liệu thật.

Mọi lệnh chạy bằng PowerShell ở thư mục gốc repo.

## 1. Cần có trước

| Phần mềm | Khi nào cần |
|---|---|
| Docker Desktop, đang chạy | Luôn cần |
| .NET SDK 10.0.404 trở lên (bản 10.0) | Sửa code, chạy test |
| Node.js 22.22 trở lên | Sửa code, chạy test, nạp dữ liệu mẫu |

## 2. Chạy app bằng Docker

1. Chép cấu hình: `Copy-Item .env.example .env`. Mở `.env` và đặt:

   | Biến | Giá trị |
   |---|---|
   | `POSTGRES_PASSWORD` | Mật khẩu chủ cơ sở dữ liệu |
   | `APP_DB_PASSWORD` | Mật khẩu tài khoản của app, khác mật khẩu trên, chỉ chữ và số |
   | `LAN_IP` | IP của máy trong Wi-Fi, xem bằng `ipconfig` |

2. Tạo bảng dữ liệu. Chạy lại lệnh này mỗi khi có migration mới:

   ```powershell
   docker compose run --rm --build migrate
   ```

3. Tạo tiệm và chủ tiệm đầu tiên, **một lần**. Mật khẩu gõ vào sẽ không hiện:

   ```powershell
   docker compose run --rm --build app init
   ```

4. Muốn dùng phần phòng trọ thì tạo thêm tài khoản cấp cao nhất, **một lần**:

   ```powershell
   docker compose run --rm --build app create-super-admin
   ```

5. Bật app, rồi mở https://localhost:8443:

   ```powershell
   docker compose up -d --build
   ```

   Trình duyệt cảnh báo bảo mật vì chứng chỉ do máy tự cấp. Trên máy thử, chọn "Nâng cao" rồi "Tiếp tục".

Dừng app, dữ liệu vẫn giữ: `docker compose stop`. Xem log: `docker compose logs app --tail 100`.

## 3. Nạp dữ liệu mẫu (không bắt buộc)

Tạo hàng hoá, đơn 7 ngày qua, khách nợ, phiếu kho, phiếu quỹ cho phần rửa xe. App phải đang chạy và đã qua bước `init`.

```powershell
docker compose cp caddy:/data/caddy/pki/authorities/local/root.crt caddy-root.crt
$env:NODE_EXTRA_CA_CERTS = "caddy-root.crt"
node scripts/seed-demo-data.mjs
```

Lệnh hỏi tài khoản chủ tiệm, và tạo thu ngân `thungan.mau`, mật khẩu `thungan2026`. Đã có dữ liệu mẫu thì lệnh từ chối.

## 4. Thử trên điện thoại

1. Cho điện thoại và máy vào cùng Wi-Fi. `LAN_IP` trong `.env` phải đúng IP của máy; đổi thì chạy lại `docker compose up -d`.
2. Lấy chứng chỉ bằng dòng lệnh đầu của phần 3, chuyển file `caddy-root.crt` sang điện thoại và cài ([cách cài](install-shop-pc.md#5-cài-chứng-chỉ-lên-điện-thoại)). Chỉ cài lên điện thoại dùng để thử.
3. Mở `https://<LAN_IP>:8443`.

Không vào được thì kiểm tra tường lửa Windows có cho cổng 8443 ở mạng riêng.

## 5. Chạy để sửa code

Cơ sở dữ liệu chạy trong Docker; backend và giao diện chạy thẳng trên máy để thấy thay đổi ngay. Làm xong phần 2 trước.

1. Bật cơ sở dữ liệu: `docker compose up -d db`.
2. Đặt chuỗi kết nối, **một lần**. Thay `<APP_DB_PASSWORD>` bằng giá trị trong `.env`:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:App" "Host=127.0.0.1;Port=54321;Database=app_managers_dev;Username=app_managers_app;Password=<APP_DB_PASSWORD>" --project backend/src/AppManagers.Host
   ```

3. Chạy backend ở http://localhost:5054:

   ```powershell
   dotnet run --project backend/src/AppManagers.Host
   ```

4. Mở cửa sổ khác, chạy giao diện ở http://localhost:5173:

   ```powershell
   npm ci --prefix frontend          # lần đầu
   npm run dev --prefix frontend
   ```

   Lỗi đã biết: ở địa chỉ này, thao tác ghi (kể cả đăng nhập) có thể bị chặn với mã `ORIGIN_NOT_ALLOWED`. Khi đó thử bằng bộ Docker ở phần 2.

5. Tính năng tải và nạp bản sao lưu cần chương trình `gpg`. Trên Windows, dùng bản có sẵn trong Git:

   ```powershell
   dotnet user-secrets set "Backup:GpgPath" "C:\Program Files\Git\usr\bin\gpg.exe" --project backend/src/AppManagers.Host
   ```

## 6. Kiểm tra trước khi giao code

| Việc | Lệnh |
|---|---|
| Build backend | `dotnet build AppManagers.slnx` |
| Test backend | `dotnet test --solution AppManagers.slnx` |
| Chạy một lớp test | `dotnet test --solution AppManagers.slnx --filter-class "*ShopInitializerTests"` |
| Kiểm tra giao diện | `npm run lint --prefix frontend`<br>`npm run format:check --prefix frontend`<br>`npm test --prefix frontend`<br>`npm run build --prefix frontend` |

Test backend tự tạo cơ sở dữ liệu tạm rồi xoá, không đụng bộ thử, nhưng cần Docker đang chạy.

Đọc [quy ước code](../code-conventions.md) trước khi sửa. Những điểm hay quên:

- **Đổi cấu trúc dữ liệu:** tạo migration bằng `./scripts/add-migration.ps1 TenMigration`, không sửa migration đã chạy trên dữ liệu thật.
- **Thêm gói NuGet:** build lại và commit cả các file `packages.lock.json`, nếu không sẽ không build được image.
- **Tiền:** dùng số nguyên (đồng), làm tròn bằng `MoneyRounding`. Dùng `double`, `float` hay `Math.Round` sẽ bị báo lỗi lúc build.
- **Hoá đơn và phiếu:** huỷ, hoặc xoá qua Thùng rác. Không tự viết lệnh xoá dòng.

Xem dữ liệu thử: `docker compose exec db psql -U app_managers -d app_managers_dev`. Trong đó, `\dt` liệt kê bảng, `\dt rental.*` là bảng phòng trọ, `\q` để thoát.

## 7. Lỗi hay gặp

| Hiện tượng | Cách xử lý |
|---|---|
| `Chép .env.example thành .env...` | Chưa có `.env`, hoặc mật khẩu còn trống |
| Lệnh docker đứng yên hoặc báo không kết nối được | Chờ Docker Desktop chạy xong rồi chạy lại |
| Trang báo 400 | Địa chỉ đang mở không phải `localhost` hay `LAN_IP` trong `.env` |
| Cổng 54321 hoặc 8443 đã bị dùng | Tắt chương trình đang dùng cổng đó |
| App lỗi sau khi lấy code mới | Chạy lại lệnh `migrate` ở phần 2, rồi `docker compose up -d --build` |
