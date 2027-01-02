# Quy ước code

Dành cho người sửa code. Cách cài công cụ, chạy app và chạy test ở [chạy thử và phát triển](guides/development.md). Nghiệp vụ ở [tài liệu thiết kế](design/README.md).

## 1. Cấu trúc

Một ứng dụng, một cơ sở dữ liệu. Phần chung và hai module rửa xe, phòng trọ. **Hai module không tham chiếu nhau**, phần chung không tham chiếu module.

| Project | Trách nhiệm |
|---|---|
| `AppManagers.Host` | Khởi động, đăng nhập bằng cookie, API phần chung, lệnh quản trị (`Commands/`), phục vụ giao diện |
| `AppManagers.Shared` | Nghiệp vụ dùng chung: người dùng, cài đặt, nhật ký, sao lưu, làm tròn tiền, giờ Việt Nam |
| `AppManagers.Infrastructure` | Cơ sở dữ liệu, migration, khoá dòng, cấp mã, mã hoá file sao lưu |
| `AppManagers.Analyzers` | Luật riêng báo lỗi lúc build |
| `Modules/CarWash`, `Modules/Rental` | Mỗi module gồm `Domain`, `Application`, `Infrastructure`, `Api` |

Chiều tham chiếu trong module: `Api` → `Application` → `Domain`; `Infrastructure` → `Application`, `Domain`. Test kiến trúc báo đỏ khi sai chiều.

| Thư mục trong `frontend/src` | Nội dung |
|---|---|
| `app/` | Khung trang, menu, đường dẫn |
| `features/` | Từng phần nghiệp vụ; `car-wash` và `rental` không import chéo |
| `shared/` | Gọi API, form, định dạng, thành phần dùng chung |
| `calculations/` | Nơi duy nhất tính tiền trên giao diện |
| `storage/` | Dữ liệu lưu trên máy để bán khi mất mạng |

Không dùng: microservices, message broker, Redis, JWT, CORS, MediatR, AutoMapper, repository chung `IRepository<T>`.

Những việc chỉ có **một nơi** làm, không viết lại ở chỗ khác:

| Việc | Nơi làm |
|---|---|
| Làm tròn tiền | `MoneyRounding` |
| Đổi tồn kho, giá vốn | `StockLedger` |
| Đã thu, còn nợ của hoá đơn phòng | `BillBalances` |
| Tiền cọc đang giữ | `DepositBalances` |
| Chống ghi trùng phiếu | `IdempotencyCheck` |
| So vai trò trên giao diện | `userRole.ts` |
| Quyền vào từng khu trọ | `RentalAccess` |

## 2. Quy tắc bắt buộc

### Tiền và số

- Tiền là số nguyên, đơn vị đồng (`long`, `bigint`). Số lượng, phần trăm là `decimal`, `numeric`. Không dùng `double`, `float`.
- Làm tròn bằng `MoneyRounding`, nửa đồng làm tròn ra xa số 0.
- Máy chủ luôn tính lại tiền. Giao diện chỉ tính để xem trước, bằng `BigInt`.
- Doanh thu khác tiền thu vào quỹ. Thu nợ không phải doanh thu.

### Ghi dữ liệu

- Hoá đơn, phiếu thu, số nợ và trừ kho ghi trong **một transaction**.
- Khoá dòng theo đúng thứ tự, khoá trước rồi mới đọc: mã chống trùng → đơn chờ → đơn → phiếu → khách → sản phẩm → người dùng → bộ đếm mã. Cùng loại thì theo id tăng dần.
- Đơn khoá bằng `FOR UPDATE`; phiếu, khách, sản phẩm, người dùng bằng `FOR NO KEY UPDATE`.
- Đơn, lần thanh toán và mọi loại phiếu có mã chống trùng. Gửi lại không được ghi hai lần.
- Mã HD, DH, phiếu lấy từ bảng `counters` trong cùng transaction, không dùng `SEQUENCE`.
- Không tự xoá dòng đã ghi: huỷ, hoặc xoá qua Thùng rác (mục 4.12).
- Đổi cấu trúc bằng migration. Không sửa migration đã chạy trên dữ liệu thật.

### Thời gian

- Lưu `timestamptz` theo UTC, chia ngày theo `Asia/Ho_Chi_Minh`.
- Dùng giờ máy chủ, trừ giờ bán của đơn ngoại tuyến.

### Quyền và dữ liệu riêng

- Mọi API kiểm tra quyền ở máy chủ. Ẩn nút là chưa đủ.
- Thu ngân nhận kiểu trả về riêng, không có giá vốn, lợi nhuận, số dư quỹ.
- Điện thoại không lưu giá vốn, báo cáo, quỹ.
- Không ghi mật khẩu, cookie, thông tin khách vào log.

### Ngoại tuyến

- Cập nhật app không được làm mất đơn chờ trên điện thoại. Máy chủ phải nhận được đơn từ bản app liền trước.
- Giao diện gọi API bằng đường dẫn tương đối `/api/...`.

### Giao diện

- Vùng bấm từ 48 × 48 px. Không vỡ ở màn 360 px và chữ 130%. Mỗi màn một nút chính.
- Đủ các trạng thái: đang tải, trống, lỗi, mất mạng, không có quyền, đang gửi.

## 3. Đặt tên

- Tiếng Anh cho mọi thứ thuộc code: file, lớp, hàm, biến, API, JSON, enum, bảng, cột, test, migration.
- Tiếng Việt cho tài liệu, chú thích và chữ trên giao diện.
- Một khái niệm một từ, theo [từ vựng](design/glossary.md). Từ mới thì thêm vào đó trước. Test đọc file này để so tên bảng và cột.

## 4. Cách viết

- Chọn cách dễ đọc hơn cách ngắn. Tên nói đúng ý định, biến có/không đặt dạng `isPaid`.
- Mỗi hàm một việc. Return sớm, tránh `if` lồng nhau.
- Không dùng tham số `bool` để đổi cách chạy của hàm.
- Chú thích nói **vì sao** và dẫn mục tài liệu, không kể lại code.
- Không có `catch` rỗng. TypeScript bật `strict`, không dùng `any`.
- Thêm thư viện thì kiểm tra giấy phép cho thương mại và còn được bảo trì.

Cảnh báo được coi là lỗi. Một số luật riêng:

| Mã | Cấm | Dùng thay |
|---|---|---|
| RS0030 | `Math.Round`, `Floor`, `Ceiling`... (danh sách ở `BannedSymbols.txt`) | `MoneyRounding` |
| AM0001 | `double`, `float` | `long`, `decimal` |
| AM0002 | Ép `decimal` sang số nguyên | `MoneyRounding` |

## 5. Khi thay đổi

| Thay đổi | Phải làm thêm |
|---|---|
| Entity hoặc cấu hình EF | `./scripts/add-migration.ps1 TenMigration`; ràng buộc CHECK với cột có thể trống dùng `IS NULL` |
| Bảng mới | Thêm vào [từ vựng](design/glossary.md), và khai trong `CarWashBackup` hoặc `RentalBackup` để có trong bản sao lưu |
| Gói NuGet | Build lại, commit `packages.lock.json` |
| Tham chiếu giữa project | Sửa `AllowedReferences` trong `ProjectReferenceTests` |
| Biến môi trường | Sửa `.env.example` tương ứng và hướng dẫn cài đặt |
| Công thức tiền, kho | Test theo ví dụ mục 6.2–6.6; không sửa kết quả mong đợi để test qua |
| Quy tắc nghiệp vụ | Hỏi chủ tiệm, sửa tài liệu thiết kế và [nhật ký quyết định](design/decision-log.md) trước |

Test transaction và khoá dòng chạy với PostgreSQL thật, không dùng cơ sở dữ liệu giả.

## 6. Commit và bí mật

- Mỗi commit một việc, build và test liên quan phải qua. Nội dung tiếng Anh, mở đầu bằng gitmoji, có mã yêu cầu nếu có: `✨ Add order payment (F07)`.
- Không commit mật khẩu, chuỗi kết nối, khoá, chứng chỉ, bản sao lưu. Giá trị thật chỉ để trong `.env` hoặc `dotnet user-secrets`.
- Biến `VITE_*` ai mở trang cũng đọc được, không đặt bí mật vào đó.
- Lỡ commit bí mật thì đổi bí mật đó ngay; xoá file ở commit sau là chưa đủ.

## 7. Phát hành phiên bản

Số phiên bản dạng `1.2.3`: tăng số đầu khi đổi lớn, số giữa khi thêm tính năng, số cuối khi sửa lỗi.

1. Chạy đủ phần kiểm tra ở [chạy thử và phát triển](guides/development.md#6-kiểm-tra-trước-khi-giao-code).
2. Thêm phiên bản mới vào đầu [CHANGELOG.md](../CHANGELOG.md), ghi rõ có migration hay biến môi trường mới không.
3. Commit, rồi gắn thẻ: `git tag -a v1.2.3 -m "v1.2.3"`, `git push origin v1.2.3`.
4. Build image từ đúng thẻ đó, dùng cùng số: `app-managers:1.2.3`.
