# Rà soát hoàn tất giai đoạn 1 (bước 10)

Ngày 06/12/2026. Theo phần Git của `CLAUDE.md`: 5 agent đọc toàn bộ code giai đoạn 1 (từ commit `b13c862`).

- `code-reviewer`: clean code, kiến trúc.
- `security-auditor`: bảo mật.
- `business-rules-reviewer`: tiền, giá sau giảm.
- `database-reviewer`: bảng, migration, truy vấn.
- `ui-reviewer`: giao diện.

Không có lỗi Nghiêm trọng. Quét thư viện (`dotnet list package --vulnerable`, `npm audit`): không có lỗ hổng.

## Đã sửa

| Nhận xét | Agent | Sửa |
|---|---|---|
| Giá vốn gõ "185.000" lưu thành 185đ | UI, nghiệp vụ, clean code | Dấu chấm là ngăn nghìn (8.5). Dấu chấm sai chỗ như "185.5" thì báo lỗi, không đoán |
| Form sản phẩm không hỏi lại khi thoát sau lần lưu lỗi hoặc Lưu và thêm tiếp | clean code | Chặn thoát lại khi lưu lỗi hoặc form ở lại để nhập tiếp |
| Vi phạm ràng buộc đã biết ra lỗi 500 | clean code, CSDL | `UnitOfWork` đổi trùng tên đăng nhập, trùng tên thư mục, xoá sản phẩm đã có trong đơn thành `Conflict` (mục 5 thiết kế). Ràng buộc lạ vẫn 500 |
| `pending_orders.payload` là `jsonb`, 9.3 ghi `json` nguyên văn | CSDL | Migration `KeepPendingOrderPayloadVerbatim` |
| Nhật ký lọc theo ngày không có chỉ mục | CSDL | Migration `AddAuditLogCreatedAtIndex` |
| Danh sách sản phẩm đọc hết bảng dòng đơn | CSDL, clean code | Tra chỉ mục theo từng sản phẩm trong một câu SQL |
| Image `postgres:17` có thể đổi nền Debian | CSDL | Ghim `postgres:17-trixie` (agent đề xuất `bookworm`, nhưng DB thử đang chạy trên trixie; ghim bookworm sẽ lệch collation) |
| Record có mật khẩu, mã phiên chưa che khi `ToString` | bảo mật | Che 5 record; test quét mọi record có thuộc tính `*Password*`, `*Token*` |
| Lệnh `init`, `reset-password` in tên đăng nhập chưa chuẩn hoá | clean code | In tên chữ thường như đã lưu |
| Nút Lưu form sản phẩm không dính dưới màn | UI | Nút chính là con trực tiếp của form |
| Dòng thư mục M10 chỉ bấm được vào chữ tên | UI | Liên kết phủ cả thẻ, nút ⋯ vẫn riêng |
| Lọc Ngừng bán trống báo "Chưa có sản phẩm" | UI, clean code | Câu riêng cho từng trạng thái |
| Chạm ô số không chọn hết số cũ (8.3) | UI | Giá bán, giảm giá, giá vốn |
| Viền focus nút Tạo đơn, tab thư mục bị mất; thẻ cuối nằm dưới nút dính; giá sau giảm đọc lại mỗi phím | UI | Sửa CSS, bỏ `aria-live` |
| Nút Xoá sát nút chính | UI | Xoá đặt trên các nút khác |
| Mục menu tài khoản, lựa chọn vai trò sát nhau | UI | Cách 8 px |
| Từ vựng thiếu động từ Lock, Hide, Discontinue... | clean code | Thêm mục "Việc trên bản ghi" vào `.claude/glossary.md` |
| Chuẩn hoá chuỗi chép lại; địa chỉ tiệm thiếu NFC | clean code | Dùng chung `NameRules.Normalize` |
| Chuỗi nhật ký cài đặt tiệm ghi cứng | clean code | `ShopSettingsAudit` |
| `EnsureCanBeParent` chép lại `Get` | clean code | Dùng `Get` |
| Trang sản phẩm tự gọi invalidate, ghép hai trạng thái màn hai lần | clean code | `useRefreshProducts`, `combineScreenStates` |
| Khoá theo tên dùng hàm "mã chống trùng" | clean code | Thêm `LockNamedAsync`; `LockIdempotencyKeyAsync` giữ cho đơn, phiếu như thiết kế |
| Đăng ký DI rải rác | clean code | `AddSharedUseCases` |

## Bỏ qua, có lý do

| Nhận xét | Lý do |
|---|---|
| `CategoryTree.Hide`, `Show` trả bool không ai dùng | Test dùng giá trị này để kiểm tra "ẩn lần hai không đổi gì"; không phải code chết |
| Trạng thái sản phẩm kiểm tra ở Api, kiểu giảm ở Application | Thiết kế mục 1: hình thức ở Api. Kiểu giảm phải xét cùng mức giảm nên ở Application. Trạng thái lạ tới Application là lỗi lập trình |
| Mật khẩu trống, quá dài xét trước khoá tạm | Chỉ đổi câu báo, không lộ thông tin, không sai dữ liệu |
| Đẩy phiên máy khác bằng mã cài đặt (T6) | Phải cầm được máy của người kia; chỉ gây phiền, không lấy được quyền |
| Image chỉ ghim bản chính | App, Caddy giữ như cũ để nhận bản vá; riêng PostgreSQL đã ghim nền Debian |

## Để sau

- Mất mạng (7.0): làm mờ nút ghi khi ngoại tuyến, ghi "Cập nhật lúc 14:05" trên dữ liệu cũ. Đụng mọi màn M10, M11, M20; làm thành một việc riêng.
- Ô tiền nhảy con trỏ về cuối khi sửa giữa chuỗi: thử trên điện thoại thật trước.
- Nút bị mờ khi đang gửi làm mất focus bàn phím (Lên trên, Ẩn, Ngừng bán).
- Chữ khi đang gửi: "Đang thêm…", "Đang chuyển…" khác "Đang lưu..." ở 7.0.
- Cách báo lỗi máy chủ dưới ô viết 5 kiểu (`categoryFormErrors`, `productFormErrors`, M20): gộp một hàm chung.
- Khung xác nhận chép hai lần (`DeleteWithConfirm`, khoá người dùng): tách `ConfirmPanel`.
- `User.cs` sắp thành viên lộn xộn.
- Giai đoạn 2: kiểu trả về riêng cho M03 không có giá vốn, có test JSON; một hàm giá mới dùng chung cho sản phẩm và dòng đơn; thêm CHECK quan hệ tiền của dòng đơn (6.1 quy tắc 1, 5, 6); thêm dòng đơn khoá sản phẩm, có test chạy song song với xoá.
- Giai đoạn 3: xoá sản phẩm kiểm tra thêm phiếu kho, thẻ kho; đổi lỗi khoá ngoại tương ứng.
- Khi làm M08, M14: cân nhắc chỉ mục một phần `status = 'DRAFT'` và chỉ mục `fund_entries.occurred_at`.

## Lệch thiết kế cần chốt

Thiết kế mục 1, 4 ghi repository "chỉ nạp và thêm; không khoá, không lưu", khoá sản phẩm qua `ICarWashRowLocks`, phần đọc qua `I...Queries`. Code thật:

- Repository tự khoá dòng: `ProductRepository.FindForUpdateAsync`, `UserRepository`.
- `UserSessionRepository` ghi thẳng bằng `ExecuteUpdateAsync`.
- Repository trả kiểu đọc: `CategoryRepository.ListSummariesAsync`, `UserRepository.ListAsync`.
- Chưa có `ICarWashRowLocks`.

Cần chọn: sửa thiết kế cho khớp code, hoặc tách `ICarWashRowLocks` và `I...Queries` đầu giai đoạn 2 (khi thứ tự khoá đơn, khách, sản phẩm bắt đầu quan trọng).

## Câu hỏi cho người dùng

Đã trả lời ngày 06/12/2026, ghi ở tài liệu 1.19: (1) chia theo địa chỉ cộng tên đăng nhập (T36); (2) làm theo 11.5; (3) giá vốn 4 số lẻ (T37); (4) đổi sang giảm VNĐ (T39); (5) coi như không giảm (T38). Lệch repository: người dùng hỏi thêm ảnh hưởng, chưa chốt.

1. **Giới hạn đăng nhập (T21) trên Docker Desktop.** App thấy mọi điện thoại cùng một địa chỉ (`PROGRESS.md`, bước 2), nên 10 lần trong 15 phút là hạn mức chung của cả tiệm. Một người trong Wi-Fi tiệm chặn được việc đăng nhập của mọi người. Chọn: chia theo (địa chỉ, tên đăng nhập) cộng hạn mức chung rộng hơn; hoặc tìm cách cho app thấy IP thật rồi giữ T21.
2. **Nhật ký đăng nhập.** Mục 11.5 ghi "Đăng nhập, sai mật khẩu nhiều lần". Bước 6 đã quyết định không ghi (lý do "F36 chỉ ghi thay đổi"), trái tài liệu. Có làm theo 11.5 không: ghi `LOGIN` khi đăng nhập được và một dòng khi bị khoá tạm?
3. **Giá vốn có số lẻ không** (5.2, M11 chưa ghi cách nhập). Hiện cho tối đa 4 số lẻ, dấu phẩy là số lẻ.
4. **4.10 quy tắc 8, thu thiếu** "cộng phần thiếu vào giảm giá cả đơn (VNĐ)": đơn đang giảm cả đơn theo % thì đổi sang VNĐ, hay giữ %? Cần chốt trước giai đoạn 2.
5. **Giảm mặc định 0đ hoặc 0%**: chép sang dòng đơn có hiện "Giảm 0đ" không, hay coi như không giảm?
