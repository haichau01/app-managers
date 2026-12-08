# Hướng dẫn đưa bản demo lên Neon và Render

Bản demo dùng để xem thử app qua Internet, **không dùng để bán thật**. Bản thật cài ở máy tại tiệm, theo `work/huong-dan-ban-that.md`.

Cách chạy:

- **Cơ sở dữ liệu:** Neon, project `wandering-sound-94975078`, nhánh `production`.
- **App:** Render, một dịch vụ Docker. Backend gửi luôn giao diện React, nên không cần dịch vụ riêng cho giao diện.
- **Mã nguồn:** repo GitHub riêng tư `haichau01/app-managers`. Render tự deploy lại mỗi khi có thay đổi được đẩy lên nhánh `main`.
- **Địa chỉ demo:** https://app-managers-g2zc.onrender.com

Không ghi mật khẩu hay chuỗi kết nối vào tài liệu này, hay vào bất kỳ file nào trong repo.

## 1. Tạo cơ sở dữ liệu trên Neon

Chạy các lệnh ở thư mục gốc repo, bằng PowerShell. Máy cần có Docker Desktop (dùng `psql` trong container) và .NET SDK.

1. Cài Neon CLI rồi đăng nhập: `npm i -g neonctl`, rồi `neon login`.
2. Nối repo với project bằng lệnh `neon init --no-config`, rồi chọn project. Lệnh này ghi `DATABASE_URL` và `DATABASE_URL_UNPOOLED` vào `.env`. File `.env` và `.neon` không được commit.
3. Tạo tài khoản ít quyền `app_managers_app` trên Neon, đặt mật khẩu ngẫu nhiên, dùng tài khoản chủ trong `DATABASE_URL_UNPOOLED`. Lưu ý:
   - Neon không cho đặt `NOSUPERUSER`, `NOREPLICATION`, `NOBYPASSRLS`. Chỉ dùng `LOGIN NOCREATEDB NOCREATEROLE`. Tài khoản mới vốn không có các quyền kia.
   - Lệnh `migrate` tự kiểm tra lại quyền của tài khoản này.
4. Đặt chuỗi kết nối cho backend trên máy:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:Migration" "Host=<host Neon>;Database=neondb;Username=<chủ>;Password=<...>;SSL Mode=Require;Channel Binding=Require" --project backend/src/AppManagers.Host
   dotnet user-secrets set "ConnectionStrings:App" "Host=<host Neon>;Database=neondb;Username=app_managers_app;Password=<...>;SSL Mode=Require;Channel Binding=Require" --project backend/src/AppManagers.Host
   ```

   Lấy host từ `DATABASE_URL_UNPOOLED`, dạng có `-pooler` là sai. Npgsql không đọc được dạng `postgres://...`, phải đổi sang dạng `Host=...;...` như trên.
5. Chạy migration: `dotnet run --project backend/src/AppManagers.Host -- migrate`.
6. Tạo tiệm và chủ tiệm đầu tiên: `dotnet run --project backend/src/AppManagers.Host -- init`.
   - Gõ tên tiệm, tên đăng nhập và mật khẩu khi được hỏi.
   - Không đưa dữ liệu vào bằng ống `|` của PowerShell. Cách đó chèn ký tự ẩn (BOM) vào đầu tên tiệm.

Bản demo hiện có tiệm "Tiệm rửa xe Demo", chủ tiệm `admin`. Mật khẩu `Admin@123` yếu, chỉ dùng để demo.

**Lưu ý:** sau bước 4, `dotnet run` trên máy sẽ nối vào Neon, không nối vào DB thử ở cổng 54321 nữa. Muốn quay lại DB thử, đặt lại `ConnectionStrings:App` theo bảng lệnh trong `.claude/CLAUDE.md`.

## 2. Đưa mã nguồn lên GitHub

1. Đăng nhập GitHub: `gh auth login`.
2. Tạo repo riêng tư và đẩy mã nguồn lên: `gh repo create app-managers --private --source . --remote origin --push`.
3. Kiểm tra repo đã ở chế độ riêng tư: `gh repo view app-managers --json visibility`. Kết quả phải là `PRIVATE`.

## 3. Deploy lên Render

Cấu hình nằm ở `render.yaml`, Render gọi đó là Blueprint.

1. Vào https://dashboard.render.com, chọn **New → Blueprint**.
2. Kết nối GitHub và cho Render quyền đọc repo `app-managers`, rồi chọn repo đó.
3. Render hỏi giá trị `ConnectionStrings__App`:
   - Chạy `dotnet user-secrets list --project backend/src/AppManagers.Host` để xem chuỗi kết nối.
   - Chỉ dán dòng `ConnectionStrings:App`, là tài khoản `app_managers_app`.
   - **Không** dán dòng `Migration`: đó là tài khoản chủ, có toàn quyền.
4. Bấm **Apply** và chờ build. Lần đầu mất vài phút.
5. Xem địa chỉ Render cấp ở trang dịch vụ, ví dụ `app-managers-g2zc.onrender.com`:
   - Nếu khác giá trị `AllowedHosts` trong `render.yaml` thì sửa file, commit rồi đẩy lên.
   - Trước khi sửa, mọi yêu cầu bị trả lỗi 400.

Các biến trong `render.yaml`:

| Biến | Giá trị | Vì sao |
|---|---|---|
| `PORT` | `8080` | Cổng app nghe trong image |
| `AllowedHosts` | địa chỉ Render cấp | App chỉ nhận yêu cầu gửi tới đúng địa chỉ này. Để trống hoặc `*` thì app không khởi động |
| `ReverseProxy__TrustedNetworks__0`, `__1` | `0.0.0.0/0`, `::/0` | Render nhận HTTPS rồi chuyển vào app bằng HTTP, từ địa chỉ không cố định (xem dưới) |
| `ConnectionStrings__App` | nhập trên trang Render | Chuỗi kết nối Neon của tài khoản app |

**Vì sao tin mọi địa chỉ proxy:**

- Nếu không tin proxy, app thấy yêu cầu là `http` trong khi trang gửi từ `https`. App sẽ chặn mọi thao tác ghi, kể cả đăng nhập, với lỗi `ORIGIN_NOT_ALLOWED`.
- Thử chỉ tin dải `10.0.0.0/8` thì không được.
- Trên Render chỉ proxy của Render gửi tới được app. App chỉ đọc chặng cuối, do Render tự thêm, nên người dùng không giả được.
- Cách này chỉ dùng cho Render. Bản thật ở tiệm vẫn chỉ tin đúng IP của Caddy.

## 4. Kiểm tra sau khi deploy

1. Mở địa chỉ demo. Lần đầu sau một lúc không dùng, phải chờ khoảng 50 giây vì gói miễn phí tự ngủ.
2. Đăng nhập `admin` / `Admin@123`, rồi tạo thử một đơn.

Hoặc kiểm tra bằng lệnh:

```bash
U=https://app-managers-g2zc.onrender.com
curl -s -o /dev/null -w "%{http_code}\n" $U/api/health      # 200
curl -s -X POST -H "Origin: https://evil.example" -o /dev/null -w "%{http_code}\n" $U/api/auth/logout   # 403: trang lạ bị chặn
```

## 5. Gặp lỗi

| Hiện tượng | Nguyên nhân | Cách sửa |
|---|---|---|
| Mọi trang báo lỗi 400 | `AllowedHosts` khác địa chỉ Render | Sửa `render.yaml`, đẩy lên |
| Đăng nhập báo lỗi, API trả `ORIGIN_NOT_ALLOWED` | App không thấy `https` | Kiểm tra hai biến `ReverseProxy__TrustedNetworks` |
| App không khởi động, log có `ReverseProxy:TrustedNetworks` | Dải địa chỉ viết sai | Viết đủ dạng `0.0.0.0/0`, không còn bit sau dải |
| Lỗi kết nối cơ sở dữ liệu | Sai chuỗi kết nối, hoặc Neon đang ngủ | Kiểm tra `ConnectionStrings__App` trên Render, mở lại sau vài giây |
| Lần mở đầu rất chậm | Gói miễn phí của Render tự ngủ | Chờ, hoặc nâng gói |

## Giới hạn của bản demo

- Giới hạn số lần đăng nhập sai có thể tính chung cho nhiều người. Sau Render, app có thể không đọc đúng IP thật của từng người. Chưa kiểm tra.
- Dữ liệu ở nhánh `production` của Neon. Không có bản sao lưu WAL-G như bản thật.
- Muốn xoá dữ liệu demo: dùng lệnh `reset-test-data` với tài khoản chủ Neon, và chỉ chạy khi đã đồng ý cho đúng lần đó.
