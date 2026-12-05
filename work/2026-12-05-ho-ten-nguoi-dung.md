# Kế hoạch: tách tên người dùng thành Họ và Tên

Ngày: 05/12/2026. Trạng thái: **đã duyệt 05/12/2026**, đang làm. Tài liệu đã lên 1.15 (T26, T27).

## 1. Người dùng đã chốt (05/12/2026)

| Câu hỏi | Chốt |
|---|---|
| Chia tên | Hai ô: **Họ và tên đệm** (`last_name`, không bắt buộc) và **Tên** (`first_name`, bắt buộc). Ví dụ "Nguyễn Văn Lan": họ "Nguyễn Văn", tên "Lan" |
| Góc phải menu ngang | Hình tròn có chữ cái đầu của Tên, rồi Tên và ▾. Ví dụ `(L) Lan ▾`. Tên dài thì cắt bằng "…" |
| Chỗ khác (người tạo, người thu tiền, sổ quỹ, danh sách người dùng, khung tài khoản) | Họ tên đầy đủ "Nguyễn Văn Lan" |
| Thu ngân trên máy tính | Đổi giống chủ tiệm: nút tài khoản thay cho mục "Tài khoản tôi" |

## 2. Thay đổi so với tài liệu (cần tăng phiên bản 1.15)

| Chỗ | Hiện tại | Sau khi sửa |
|---|---|---|
| 9.3, bảng `nguoi_dung` | `ten_hien_thi` chuỗi 100, bắt buộc | `ho_dem` chuỗi 50, không bắt buộc; `ten_rieng` chuỗi 50, bắt buộc. Họ tên đầy đủ là `ho_dem` + dấu cách + `ten_rieng`. Không dùng `ho`, `ten` vì glossary đã có quy tắc chung `ten` → `name` |
| M20, Dữ liệu người dùng | tên, vai trò, trạng thái | họ tên, vai trò, trạng thái; form có hai ô Họ và tên đệm, Tên |
| M20, Kiểm tra | | Tên bắt buộc, tối đa 50 ký tự; họ tối đa 50 ký tự |
| `.claude/glossary.md` | ten_hien_thi → `display_name` | ho_dem → `last_name`; ten_rieng → `first_name`; họ tên đầy đủ → `full_name` (chỉ tính, không lưu) |
| T20 (file thiết kế source base) | mục "Thêm ▾" | hình tròn chữ cái + Tên + ▾; khung mở ra có họ tên đầy đủ, Đổi mật khẩu, Đăng xuất |
| 3.2, thu ngân trên máy tính | mục "Tài khoản tôi" | nút tài khoản như chủ tiệm |

Menu dưới trên điện thoại giữ nguyên "Thêm" và "Tài khoản tôi" (mục 3.2). Đầu hai trang này thêm dòng "Đang đăng nhập: họ tên đầy đủ", để biết đang dùng tài khoản nào như trên máy tính.

## 3. Các bước

Mỗi bước build và test qua thì commit riêng.

### Bước A: tài liệu (📝)
- Sửa 9.3, M20, glossary, T20 như bảng mục 2. Tăng `00-MUC-LUC.md` lên 1.15 và ghi lý do.

### Bước B: dữ liệu và miền (🗃️)
- `User`: bỏ `DisplayName`, thêm `FirstName`, `LastName` (có thể trống) và `FullName` (chỉ tính, ghép ở **một chỗ** này).
- Kiểm tra: Tên bắt buộc, tối đa 50; Họ tối đa 50; cắt khoảng trắng hai đầu, Họ trống thì lưu NULL.
- Cấu hình EF và CHECK: `first_name` không trống sau khi cắt khoảng trắng.
- Migration `SplitUserDisplayName` (tạo bằng `scripts/add-migration.ps1`):
  1. Thêm `first_name`, `last_name`.
  2. Chép từ `display_name`: chữ cuối vào `first_name`, phần trước vào `last_name` (một chữ thì `last_name` là NULL). Ví dụ "Chủ tiệm thử" → họ "Chủ tiệm", tên "thử".
  3. Đặt `first_name` NOT NULL, thêm CHECK, xoá `display_name`.
- Test: `UserTests` (Tên bắt buộc, Họ trống được, độ dài, ghép họ tên); `MigrationTests`; `ConstraintTests` (Tên trống bị từ chối); test chép dữ liệu cũ trên PostgreSQL thật.

### Bước C: máy chủ và lệnh (✨)
- `/api/auth/login` và `/api/auth/me` trả `firstName` và `fullName` thay cho `displayName`. React lấy họ tên đã ghép sẵn, không tự ghép, để quy tắc chỉ nằm một chỗ.
- `SignedInUser`, `OpenSession`, truy vấn phiên lấy hai trường mới.
- Nhật ký `CREATE_USER` ghi `FirstName`, `LastName`.
- Lệnh `init` hỏi "Họ và tên đệm (có thể bỏ trống)" rồi "Tên"; `InitializeShopRequest` đổi theo.
- Test: `AuthEndpointsTests` (trường JSON mới, không còn `displayName`), `LoginServiceTests`, `ShopInitializer`, quyền tài khoản app.

### Bước D: giao diện (💄)
- `authApi.ts`, phiên: `firstName`, `fullName`.
- `AccountMenu`: nút gồm hình tròn chữ cái đầu của Tên (viết hoa, đúng chữ có dấu như "Đ"), Tên và ▾. Hình tròn dùng màu chính trên nền nhạt (8.1), không có ý nghĩa riêng nên trình đọc màn hình bỏ qua. Tên đọc của nút: "Tài khoản Lan". Tên dài cắt bằng "…", vùng bấm từ 48 px.
- Khung mở ra: "Đang đăng nhập" + họ tên đầy đủ, Đổi mật khẩu, Đăng xuất.
- Trang "Thêm" và "Tài khoản tôi" trên điện thoại: thêm dòng "Đang đăng nhập: họ tên đầy đủ".
- Test: chữ cái đầu (gồm "Đ", tên một chữ), tên đọc của nút, khung có họ tên đầy đủ; chụp 360, 1.200, 1.920 px, chữ 100% và 130%.

### Bước E: chạy thử và review
- Chạy migration bộ thử (`docker compose run --rm --build migrate`), kiểm tra tài khoản `chutiem` được tách đúng, đăng nhập thật và xem menu.
- Review song song `code-reviewer`, `security-auditor`, `database-reviewer`, `ui-reviewer`; sửa lỗi thật, commit phần sửa.
- Cập nhật `work/PROGRESS.md` và cấu trúc trong `CLAUDE.md` nếu có đổi.

## 4. Lưu ý

- Làm trước bước 7 (M20 quản lý người dùng), để form người dùng làm luôn theo hai ô, không phải sửa hai lần.
- DB thử chỉ có một tài khoản, chưa có dữ liệu thật, nên migration chép dữ liệu ít rủi ro. Vẫn viết để chạy đúng nếu đã có nhiều người dùng.
- React và máy chủ nằm chung một image, nên đổi trường JSON không làm hỏng bản app cũ. Phiên đang mở vẫn dùng được vì máy chủ đọc tên từ DB ở mỗi lần gọi.
- Thu ngân trên máy tính: người dùng chốt đổi giống chủ tiệm (05/12/2026), mục 3.2 đã sửa ở 1.15 (T27).
