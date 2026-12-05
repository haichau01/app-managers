# Kế hoạch: bước 8 giai đoạn 1, thư mục 2 cấp (M10)

Ngày: 05/12/2026. Trạng thái: **đã duyệt 05/12/2026**, đang làm. Tài liệu lên 1.17 (T32, T33).

Yêu cầu: F03 (P1), F04 (đổi tên P1; sắp xếp, ẩn, xoá P2), F39 (P1). Màn hình: M10. Bảng: `categories`; đọc `products`, `order_lines`. Kiểm tra (mục 11 thiết kế source base): F03, F04, F39; thu ngân gọi thẳng API bị chặn. NT15 (báo cáo theo thư mục) để giai đoạn 4, nhưng `order_lines` đã lưu bản sao thư mục lúc bán nên chuyển thư mục không làm đổi số cũ.

## 1. Phạm vi

| Có ở bước 8 | Không có (để sau) |
|---|---|
| M10 trên điện thoại và máy tính: danh sách 2 cấp, thêm, đổi tên, chuyển thư mục cha, sắp xếp, ẩn/hiện, xoá | Bấm dòng mở M11 lọc theo thư mục, khung M11 bên phải trên máy tính (bước 9) |
| Số sản phẩm đang bán của từng thư mục | Nút **Quay lại đơn** khi mở từ M03 (giai đoạn 2) |
| Chuẩn hoá Unicode NFC cho mọi tên (việc treo từ bước 3) | API danh sách thư mục cho thu ngân ở M03 (giai đoạn 2) |

## 2. API (module CarWash, chỉ chủ tiệm)

| API | Việc | Nhật ký |
|---|---|---|
| `GET /api/car-wash/categories` | Mọi thư mục: id, thư mục cha, tên, thứ tự, ẩn, số sản phẩm đang bán | |
| `POST /api/car-wash/categories` | Thêm: tên, thư mục cha (có thể trống); xếp cuối | `CREATE_CATEGORY` |
| `PUT /api/car-wash/categories/{id}/name` | Đổi tên | `UPDATE_CATEGORY` |
| `PUT /api/car-wash/categories/{id}/parent` | Chuyển thư mục cha (trống là thành thư mục cha); xếp cuối nhóm mới | `UPDATE_CATEGORY` |
| `POST /api/car-wash/categories/{id}/hide`, `/show` | Ẩn, hiện | `UPDATE_CATEGORY` |
| `PUT /api/car-wash/categories/order` | Thứ tự mới của một nhóm cùng cha: gửi đủ danh sách id | `REORDER_CATEGORIES` |
| `DELETE /api/car-wash/categories/{id}` | Xoá thư mục trống, chưa từng bán | `DELETE_CATEGORY` |

Mã lỗi mới (thêm vào từ vựng trước): `CATEGORY_NOT_FOUND`, `CATEGORY_NAME_TAKEN`, `INVALID_PARENT_CATEGORY` (thư mục cha là thư mục con, thư mục đang có con thành con, tự làm cha mình), `CATEGORY_HAS_CHILDREN`, `CATEGORY_HAS_PRODUCTS` (kèm số sản phẩm cho câu M10), `CATEGORY_HAS_SALES`, `CATEGORY_ORDER_OUTDATED` (danh sách gửi lên không đúng nhóm hiện tại, ví dụ máy khác vừa thêm).

Chính sách `Owner` hiện nằm trong `Host`. Chuyển tên chính sách sang `AppManagers.Shared` để `CarWash.Api` dùng được mà không tham chiếu `Host`.

## 3. Quy tắc ghi dữ liệu

- **Một khoá cho cả cây thư mục.** Mọi việc ghi thư mục lấy khoá tư vấn `car-wash.categories` (bậc 1) rồi mới đọc. Vì sao: "tối đa 2 cấp" và "không trùng tên" cần đọc dòng khác. Ví dụ máy A đặt X làm con của P, cùng lúc máy B thêm con vào X: không khoá thì thành 3 cấp. Thư mục sửa ít nên chờ nhau không đáng kể. Bước 9 (thêm, chuyển sản phẩm) lấy cùng khoá để không chạy đua với xoá thư mục.
- **Không trùng tên, không phân biệt hoa thường** (M10), trong cùng thư mục cha và mảng. Máy chủ kiểm tra trước để báo câu rõ ràng. Ràng buộc không trùng ở PostgreSQL đổi sang so không phân biệt hoa thường (collation ICU `und-u-ks-level2`, không tất định), bằng migration mới. Có dấu vẫn khác: "Nhớt" khác "Nhot".
- **Tối đa 2 cấp:** thư mục cha phải là thư mục cấp 1; thư mục đang có con không thành con được.
- **Ẩn (T33):** mỗi thư mục lưu trạng thái ẩn riêng. Ẩn cha không sửa dòng con; con coi như ẩn khi cha ẩn. Hiện lại cha thì con trở về như trước.
- **Xoá:** chỉ khi không có thư mục con, không có sản phẩm (cả ngừng bán), và không có dòng hàng nào có `category_id` hoặc `parent_category_id` là thư mục này. Xoá hẳn dòng (thư mục không phải hoá đơn hay phiếu); nhật ký giữ tên.
- **Đổi tên, chuyển thư mục:** không đụng `order_lines` (bản sao lúc bán), nên báo cáo kỳ trước không đổi (NT10, NT15).
- Nhật ký ghi trước/sau chỉ các trường đổi.

## 4. Giao diện (`features/car-wash/catalog`)

- Danh sách theo thứ tự: thư mục cha, các con thụt vào dưới cha. Mỗi dòng: tên, số sản phẩm đang bán, nhãn "Đã ẩn". Nút **⋯** mở: Đổi tên, Chuyển thư mục cha, Ẩn/Hiện, Xoá, Lên trên, Xuống dưới (T32). Con của thư mục đang ẩn có nhãn "Ẩn theo thư mục cha".
- Nút chính **Thêm thư mục**: tên, chọn thư mục cha (mặc định "Không có, là thư mục cha").
- Xoá hỏi xác nhận; bị chặn thì báo đúng câu M10: "Thư mục còn 5 sản phẩm. Hãy chuyển sản phẩm hoặc ẩn thư mục"; đã từng bán: "Thư mục đã có hàng bán, chỉ ẩn được".
- Máy tính: bảng một cột đến bước 9 có khung M11.
- Đủ trạng thái tải, trống, lỗi, mất mạng, không có quyền, đang gửi. 360 px, chữ 130%. Thu ngân mở `/categories` thấy không có quyền (đã có).

## 5. Các bước, mỗi bước commit riêng

| Bước | Làm | Kiểm tra |
|---|---|---|
| 8a | Từ vựng: mã lỗi, việc nhật ký (📝) | |
| 8b | NFC cho tên trong `NameRules` (♻️) | Test tên dạng tổ hợp và dựng sẵn là một |
| 8c | Chuyển tên chính sách `Owner` sang `Shared`; `MapCarWashEndpoints` (♻️) | Test kiến trúc vẫn qua |
| 8d | Ràng buộc tên không phân biệt hoa thường, migration (🗃️) | Test PostgreSQL thật: "nhớt" trùng "Nhớt" cùng cha bị chặn; khác cha được |
| 8e | Miền và use case thư mục, API (✨) | Thêm, đổi tên, chuyển, ẩn, sắp xếp, xoá theo mục 3; hai máy song song không thành 3 cấp, không trùng tên; thu ngân 403; có nhật ký |
| 8f | React M10 (✨) | Test React; 360 px, 1.200 px, chữ 130% |
| 8g | Nhật ký hiện chữ tiếng Việt cho việc thư mục (💄) | |
| 8h | Thử trên bộ thử; cập nhật `PROGRESS.md`, `CLAUDE.md` (📝) | |

Review bằng agent để bước 10 (rà giai đoạn), theo `CLAUDE.md`.

## 6. Câu hỏi cho người dùng

Ghi trả lời vào đây khi đã chốt.

| # | Câu hỏi | Khuyến nghị | Chốt |
|---|---|---|---|
| 1 | Sắp xếp: kéo ☰ như M10, hay nút "Lên trên", "Xuống dưới" trong ⋯ | Nút trong ⋯: không thêm thư viện kéo thả, ngón tay không kéo nhầm khi cuộn, trình đọc màn hình dùng được. Kéo thả có thể thêm sau | Nút Lên trên, Xuống dưới (T32) |
| 2 | Ẩn thư mục cha thì thư mục con ra sao | Con giữ trạng thái riêng, nhưng không hiện ở M03 khi cha ẩn. Hiện lại cha thì con trở về như trước | Con giữ trạng thái riêng (T33) |
