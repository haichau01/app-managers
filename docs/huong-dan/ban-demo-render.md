# Bản demo trên Render

Đưa app lên Internet miễn phí để xem thử. **Không dùng để bán thật:** không có sao lưu, và gói miễn phí tự ngủ khi không ai dùng.

App chạy trên [Render](https://render.com), cơ sở dữ liệu trên [Neon](https://neon.com). Bạn cần tài khoản ở hai nơi này, một repo GitHub **riêng tư** chứa mã nguồn, và .NET SDK 10 trên máy.

## 1. Tạo cơ sở dữ liệu

1. Trên Neon, tạo project mới, chọn **PostgreSQL 17**.
2. Mở **SQL Editor**, tạo tài khoản ít quyền cho app. Thay mật khẩu bằng chuỗi ngẫu nhiên, chỉ chữ và số:

   ```sql
   CREATE ROLE app_managers_app LOGIN NOCREATEDB NOCREATEROLE PASSWORD '<MAT_KHAU_APP>';
   ```

3. Bấm **Connect**, **tắt** Connection pooling, rồi ghi lại host, tên cơ sở dữ liệu, tài khoản chủ và mật khẩu. Host có chữ `-pooler` là sai.
4. Mở PowerShell ở thư mục gốc repo, đặt hai chuỗi kết nối. Chúng chỉ có tác dụng trong cửa sổ này:

   ```powershell
   $env:ConnectionStrings__Migration = "Host=<HOST>;Database=<TEN_DB>;Username=<TAI_KHOAN_CHU>;Password=<MAT_KHAU_CHU>;SSL Mode=Require;Channel Binding=Require"
   $env:ConnectionStrings__App = "Host=<HOST>;Database=<TEN_DB>;Username=app_managers_app;Password=<MAT_KHAU_APP>;SSL Mode=Require;Channel Binding=Require"
   ```

   Phải viết đúng dạng `Host=...;`. App không đọc được dạng `postgres://...`.

5. Tạo bảng, tạo tiệm, và tạo tài khoản cấp cao nhất nếu muốn xem phần phòng trọ:

   ```powershell
   dotnet run --project backend/src/AppManagers.Host -- migrate
   dotnet run --project backend/src/AppManagers.Host -- init
   dotnet run --project backend/src/AppManagers.Host -- create-super-admin
   ```

   Đặt mật khẩu mạnh: ai cũng mở được trang đăng nhập.

Đóng cửa sổ PowerShell khi xong, để lệnh chạy sau này không nhầm vào cơ sở dữ liệu demo.

## 2. Đưa app lên Render

1. Trên Render, chọn **New → Blueprint**, kết nối GitHub và chọn repo. Render đọc cấu hình từ `render.yaml`.
2. Khi được hỏi `ConnectionStrings__App`, dán chuỗi kết nối của tài khoản `app_managers_app`. **Không** dán chuỗi của tài khoản chủ.
3. Bấm **Apply**, chờ build vài phút.
4. Xem địa chỉ Render cấp. Khác giá trị `AllowedHosts` trong `render.yaml` thì sửa file, commit rồi đẩy lên. Chưa sửa thì mọi trang báo lỗi 400.
5. Mở địa chỉ đó, đăng nhập, tạo thử một đơn. Lần mở đầu sau khi app ngủ mất khoảng 50 giây.

Hai biến `ReverseProxy__TrustedNetworks` trong `render.yaml` cho app tin mọi proxy. Cách này chỉ đúng trên Render, vì ở đó chỉ proxy của Render tới được app. Không chép sang bộ thật.

## 3. Cập nhật

Đẩy code lên nhánh `main` là Render tự cài bản mới. Có migration mới thì chạy **trước khi đẩy**: làm lại bước 4 phần 1, rồi chạy lệnh `migrate` ở bước 5.

## 4. Lỗi hay gặp

| Hiện tượng | Cách xử lý |
|---|---|
| Mọi trang báo 400 | `AllowedHosts` trong `render.yaml` khác địa chỉ Render cấp |
| Đăng nhập lỗi `ORIGIN_NOT_ALLOWED` | Kiểm tra hai biến `ReverseProxy__TrustedNetworks` |
| App không khởi động | Xem **Logs** trên Render; thường do thiếu hoặc sai một biến trong `render.yaml` |
| Lỗi kết nối cơ sở dữ liệu | Kiểm tra `ConnectionStrings__App` trên Render; thử lại sau vài giây vì Neon cũng tự ngủ |
