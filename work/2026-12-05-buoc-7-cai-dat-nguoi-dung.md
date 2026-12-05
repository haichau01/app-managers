# Kế hoạch: bước 7 giai đoạn 1, cài đặt, người dùng, nhật ký (M20)

Ngày: 05/12/2026. Trạng thái: **đã duyệt 05/12/2026**, đang làm. Tài liệu lên 1.16 (T28–T31).

Yêu cầu: F37 (P1), F36 màn xem (P2, làm sớm theo K11). Màn hình: M20. Bảng: `shop_settings`, `users`, `user_sessions`, `audit_logs`. Kiểm tra (mục 11 thiết kế source base): TC F37 "người bị khoá bị đăng xuất và không vào lại được"; TC F36; hai chủ tiệm khoá nhau song song vẫn còn một người; thu ngân không xem được nhật ký.

## 1. Phạm vi

| Có ở bước 7 | Không có (để sau) |
|---|---|
| M20: Thông tin tiệm, Người dùng, Nhật ký | Hình thức thanh toán, Tài khoản và quỹ (M13): hiện trong danh mục M20 nhưng báo "giai đoạn sau sẽ có", như các mục menu chưa làm |
| M01 hiện tên tiệm (việc còn treo từ bước 6) | Tên thiết bị |
| Chạy thử và review phần tách họ tên (bước E của [kế hoạch họ tên](2026-12-05-ho-ten-nguoi-dung.md)), gộp vào review cuối bước 7 | |

## 2. API (phần chung, ở `AppManagers.Host`)

Mọi API dưới đây chỉ cho chủ tiệm (policy `Owner`), trừ tên tiệm cho M01.

| API | Việc | Nhật ký |
|---|---|---|
| `GET /api/settings/shop-name` | Tên tiệm cho M01, mở cho người chưa đăng nhập, chỉ trả tên | |
| `GET /api/settings/shop` | Tên, địa chỉ, số điện thoại | |
| `PUT /api/settings/shop` | Sửa thông tin tiệm | `UPDATE_SHOP_SETTINGS` |
| `GET /api/users` | Danh sách: tên đăng nhập, họ tên, vai trò, trạng thái | |
| `POST /api/users` | Thêm người dùng | `CREATE_USER` |
| `PUT /api/users/{id}` | Sửa họ tên, vai trò (T28) | `UPDATE_USER` |
| `POST /api/users/{id}/lock`, `/unlock` | Khoá, mở khoá | `LOCK_USER`, `UNLOCK_USER` |
| `POST /api/users/{id}/reset-password` | Đặt lại mật khẩu, chủ tiệm gõ hai lần; máy chủ nhận một mật khẩu, React so hai ô (T30) | `RESET_PASSWORD` |
| `GET /api/audit-logs` | Nhật ký, mới nhất trước, mỗi lần 50 dòng, "Xem thêm" lấy tiếp; lọc theo khoảng ngày (chia ngày giờ Việt Nam) và người (T31) | |

Mã lỗi mới (thêm vào từ vựng trước): `USERNAME_TAKEN`, `LAST_OWNER` (khoá hoặc hạ vai trò chủ tiệm cuối cùng), `CANNOT_CHANGE_SELF` (T29), `INVALID_DATE_RANGE`, `INVALID_ADDRESS`, `INVALID_PHONE`, `USER_NOT_FOUND` (đã có). Số điện thoại: tối đa 20 ký tự, chỉ số, dấu cách, `+`, `.`, `-`.

## 3. Quy tắc ghi dữ liệu

- Khoá, mở khoá, hạ vai trò: trong một transaction, khoá dòng **mọi chủ tiệm đang hoạt động** theo id (bậc 7, `FOR NO KEY UPDATE`), rồi đếm. Hai chủ tiệm khoá nhau cùng lúc: người sau chờ, đếm lại thấy chỉ còn một nên bị từ chối. Test với PostgreSQL thật, bỏ khoá thì đỏ.
- Khoá người dùng và đặt lại mật khẩu: kết thúc mọi phiên của người đó trong cùng transaction (9.3). Phiên đã kiểm tra trạng thái ở mỗi yêu cầu, nên người bị khoá bị đăng xuất ngay ở lần gọi API kế tiếp.
- Thêm người dùng: tên đăng nhập chữ thường (T19); trùng thì báo `USERNAME_TAKEN` (dựa vào ràng buộc không trùng, không chỉ kiểm tra trước).
- Nhật ký không ghi mật khẩu hay mã băm; sửa thì ghi trước/sau chỉ các trường đổi.
- Mở khoá không xoá số lần sai mật khẩu (hai việc khác nhau: khoá do chủ tiệm và khoá tạm do sai 5 lần).

## 4. Giao diện (`features/settings`)

- Điện thoại: M20 là danh sách 5 mục, bấm vào mở trang mục. Máy tính (từ 1.200 px): danh mục trái, nội dung phải.
- Thông tin tiệm: form 3 ô, nút Lưu theo form (T24).
- Người dùng: danh sách thẻ (họ tên, tên đăng nhập, vai trò, trạng thái); nút chính "Thêm người dùng"; mỗi người mở trang chi tiết có Sửa, Khoá/Mở khoá, Đặt lại mật khẩu. Khoá và đặt lại mật khẩu hỏi xác nhận.
- Nhật ký: danh sách thời gian, người, việc (chữ tiếng Việt theo `action`), trước/sau dạng "Trường: cũ → mới". Chỉ xem. Thu ngân không có mục này và API trả 403.
- Đủ trạng thái tải, trống, lỗi, mất mạng, không có quyền, đang gửi. 360 px, chữ 130%.

## 5. Các bước, mỗi bước commit riêng

| Bước | Làm | Kiểm tra |
|---|---|---|
| 7a | Từ vựng: mã lỗi, việc nhật ký mới (📝) | |
| 7b | Thông tin tiệm: miền, API, tên tiệm cho M01 (✨) | Thu ngân gọi bị 403; chưa đăng nhập chỉ đọc được tên; có dòng nhật ký |
| 7c | Người dùng: thêm, sửa, khoá, mở khoá, đặt lại mật khẩu (✨) | TC F37; hai chủ tiệm khoá nhau song song; trùng tên song song; phiên kết thúc |
| 7d | API nhật ký (✨) | Thu ngân 403; trang tiếp không trùng, không sót dòng |
| 7e | React M20: khung, Thông tin tiệm, M01 hiện tên tiệm (✨) | Test React; 360 px, 1.200 px, chữ 130% |
| 7f | React: Người dùng (✨) | |
| 7g | React: Nhật ký (✨) | |
| 7h | Chạy migration họ tên trên bộ thử, thử thật; review `code-reviewer`, `security-auditor`, `database-reviewer`, `ui-reviewer` cho cả họ tên và bước 7; sửa, commit; cập nhật `PROGRESS.md`, `CLAUDE.md` | |

## 6. Câu hỏi cho người dùng

Ghi trả lời vào đây khi đã chốt.

| # | Câu hỏi | Chốt 05/12/2026 |
|---|---|---|
| 1 | Sửa người dùng đổi được gì | Họ tên và vai trò; tên đăng nhập không đổi; không hạ chủ tiệm cuối cùng (T28) |
| 2 | Chủ tiệm tự khoá, tự hạ vai trò, tự đặt lại mật khẩu của mình | Không cho (T29). Vẫn cần khoá dòng và đếm: A khoá B cùng lúc B khoá A thì không ai là "tự" |
| 3 | Mật khẩu mới khi đặt lại | Chủ tiệm gõ hai lần (T30) |
| 4 | Lọc nhật ký | Theo khoảng ngày và người (T31) |
