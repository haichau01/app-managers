# Kế hoạch: bước 9 giai đoạn 1, làm tròn, giá sau giảm, sản phẩm (M11)

Ngày: 05/12/2026. Trạng thái: **xong 05/12/2026**. Tài liệu lên 1.18 (T34, T35).

Yêu cầu: F05, F06 (ảnh P3: hoãn), F07, F08. Màn hình: M11; M10 bấm dòng mở M11. Bảng: `products`, `counters` (mã SP); đọc `categories`, `order_lines`. Kiểm tra (mục 11 thiết kế source base): tạo đủ 8 thư mục và sản phẩm mẫu ở M10, M11; thu ngân gọi thẳng API bị chặn. NT01, NT11 kiểm tra trọn ở giai đoạn 2 (cần M03); bước này lo phần sản phẩm của hai NT đó.

## 1. Phạm vi

| Có ở bước 9 | Không có (để sau) |
|---|---|
| Giá vốn của hàng không theo dõi kho (người dùng chốt: làm ngay, để đơn bán từ giai đoạn 2 có giá vốn) | Giá vốn tự tính của hàng theo dõi kho (giai đoạn 3) |
| `MoneyRounding` (C#), giá sau giảm của sản phẩm (C# và React, chung bộ ví dụ) | Giảm giá dòng đơn, giảm cả đơn, chia giảm giá (giai đoạn 2) |
| M11: danh sách (tìm, tab thư mục, lọc Đang bán/Ngừng bán), thêm, sửa, Lưu và thêm tiếp, Ngừng bán/Bán lại, Xoá khi chưa có trong đơn | Ảnh sản phẩm (P3) |
| Cảnh báo vàng khi trùng tên trong thư mục, vẫn lưu được | Công tắc Theo dõi tồn kho, M24 (giai đoạn 3, T5) |
| M10: bấm dòng mở M11 lọc thư mục đó | Mở M11 từ M03 và **Quay lại đơn** (F09, giai đoạn 2) |
| Ghi chú khi đổi giá: "Chỉ áp dụng khi thêm vào đơn từ bây giờ" | API sản phẩm cho thu ngân ở M03 (giai đoạn 2) |

## 2. Tính tiền

- **C#:** `MoneyRounding.ToWholeDong(decimal) → long` ở `AppManagers.Shared/Common`, `MidpointRounding.AwayFromZero`. Là file duy nhất tắt RS0030 và AM0002, ghi lý do. `ProductPricing.DiscountedPrice(salePrice, discount)` ở `CarWash.Domain/Catalog` (6.1 quy tắc 1): giảm VNĐ thì giá bán − mức giảm; giảm % thì làm tròn(giá bán × (100 − %) ÷ 100).
- **React:** `features/car-wash/calculations/` là nơi duy nhất tính tiền: phần trăm đổi sang số nguyên phần trăm (×100) rồi tính bằng `BigInt`, làm tròn nửa lên. Không nhân số thập phân của JavaScript. Ô Giá sau giảm ở form chỉ để xem; máy chủ không nhận giá sau giảm.
- **Bộ ví dụ chung:** `testdata/money-examples.json` ở gốc repo, C# và Vitest cùng đọc. Bước này có phần giá sau giảm của 6.2 (100.000 − 10% = 90.000; 280.000 − 10.000đ = 270.000), biên làm tròn (x,5 lên), 0%, 100%, giảm bằng giá bán. Giai đoạn 2 thêm phần thành tiền, chia giảm giá.

## 3. API (module CarWash, chỉ chủ tiệm)

| API | Việc | Nhật ký |
|---|---|---|
| `GET /api/car-wash/products` | Mọi sản phẩm (cả ngừng bán): id, mã, thư mục, tên, giá bán, giảm giá, đơn vị, số lẻ, nhập giá khi bán, trạng thái, có trong đơn chưa. Lọc, tìm ở React (số sản phẩm ít) | |
| `GET /api/car-wash/products/{id}` | Một sản phẩm cho form sửa | |
| `POST /api/car-wash/products` | Thêm; cấp mã `SP000001` từ `counters` | `CREATE_PRODUCT` |
| `PUT /api/car-wash/products/{id}` | Sửa các ô của form (cả thư mục), trừ trạng thái: trạng thái đổi bằng nút Ngừng bán/Bán lại | `UPDATE_PRODUCT` (chỉ trường đổi) |
| `POST /api/car-wash/products/{id}/discontinue`, `/resume` | Ngừng bán, Bán lại | `UPDATE_PRODUCT` |
| `DELETE /api/car-wash/products/{id}` | Xoá khi chưa có dòng đơn nào (mọi trạng thái đơn) | `DELETE_PRODUCT` |

Tiền là số nguyên; phần trăm, giá vốn là chuỗi (K5): máy chủ chỉ nhận chuỗi, gửi số thì báo lỗi 400. Kiểu giảm, trạng thái là chuỗi hằng ở `Application` vì `Api` không tham chiếu `Domain`. Mã lỗi mới (thêm vào từ vựng trước): `PRODUCT_NOT_FOUND`, `PRODUCT_HAS_SALES`, `INVALID_PRICE`, `INVALID_DISCOUNT`, `INVALID_UNIT` (chi tiết ở từ vựng). Thư mục không có: dùng lại `CATEGORY_NOT_FOUND`.

## 4. Quy tắc ghi dữ liệu

- Kiểm tra theo bảng 5.2: tên 1–100 ký tự (NFC như thư mục); giá bán 0–999.999.999; giảm VNĐ 0 đến giá bán; giảm % 0–100, tối đa 2 số lẻ; đơn vị tối đa 20 ký tự, trống thành không có.
- **Thêm, sửa lấy khoá cây thư mục** `car-wash.categories` rồi mới đọc thư mục, như M10 (sửa luôn lấy, cho đơn giản; sản phẩm sửa ít). Vì sao: không chạy đua với xoá thư mục (hiện chỉ có khoá ngoại chặn, thành lỗi 500). Sửa, ngừng bán, xoá khoá dòng sản phẩm.
- **Xoá và kiểm tra "có trong đơn"** chạy sau khi khoá dòng sản phẩm. Giai đoạn 2, thêm dòng đơn phải đọc sản phẩm có khoá, để không xoá mất sản phẩm vừa được thêm vào đơn. Ghi việc này vào `PROGRESS.md`.
- Trùng tên trong thư mục: máy chủ **không** chặn (5.2). React tự so với danh sách đã tải (không phân biệt hoa thường) và hiện cảnh báo vàng.
- Đổi giá không đụng `order_lines` (giá lấy lúc thêm vào đơn, B9).
- Thêm ràng buộc CHECK bằng migration mới: `discount_amount <= sale_price`, `sale_price <= 999999999`, nhập giá khi bán thì không có giảm giá mặc định (T34). Vì sao: máy chủ là chốt cuối; giảm lớn hơn giá làm giá sau giảm âm.

## 5. Giao diện (`features/car-wash/catalog/products`)

- Danh sách: ô tìm (theo tên không dấu và mã) → tab thư mục (Tất cả, các thư mục cha; thư mục có con thì hiện con dưới dạng chọn thêm) → lọc Đang bán/Ngừng bán → mỗi dòng: tên, mã, giá bán, giá sau giảm nếu có giảm, đơn vị, nhãn "Ngừng bán", "Nhập giá khi bán" → nút chính **Thêm mới sản phẩm** (tự điền thư mục đang mở).
- Form: Tên* → Thư mục* → Giá bán* → Giảm giá (VNĐ/%) → Giá sau giảm (chỉ xem) → Đơn vị (gợi ý lần, lít, cái, chai, bộ hoặc tự gõ) → Cho phép số lượng lẻ → Nhập giá khi bán (bật thì ẩn giảm giá, lưu thì xoá, T34) → Giá vốn (từ 0) → Trạng thái → **Lưu** cố định dưới; **Lưu và thêm tiếp** giữ thư mục. Thoát khi chưa lưu thì hỏi lại.
- Chi tiết sản phẩm có Ngừng bán/Bán lại; Xoá chỉ hiện khi chưa có trong đơn, hỏi lại trước khi xoá.
- Máy tính: danh sách dạng bảng, form mở trang riêng như điện thoại. Khung ghép M10 + M11 và form khung phải để bước 10, sau khi thử điện thoại thật.
- Đủ trạng thái tải, trống, lỗi, mất mạng, không có quyền, đang gửi. 360 px, chữ 130%, vùng bấm 48 px. Thu ngân mở `/products` thấy không có quyền.

## 6. Câu hỏi cho người dùng

Ghi trả lời vào đây khi đã chốt.

| # | Câu hỏi | Khuyến nghị | Chốt |
|---|---|---|---|
| 1 | Ô **Giá vốn** ở M11 (hàng không theo dõi kho) làm ngay bước 9 hay để giai đoạn 4 (báo cáo lợi nhuận) | Làm ngay: giai đoạn 2 chép giá vốn vào dòng đơn lúc hoàn tất. Không có ô này thì đơn bán trước giai đoạn 4 có giá vốn 0, lợi nhuận sai | Làm ngay |
| 2 | Bật **Nhập giá khi bán** thì giảm giá mặc định đang có làm gì | Xoá giảm giá mặc định khi lưu. Để ẩn mà vẫn áp dụng thì người bán không biết vì sao giá bị giảm | Xoá khi lưu (T34) |
| 3 | Máy tính: M10 thư mục trái, M11 phải; M11 form là khung phải. Làm hết ở bước 9 hay chỉ bảng | Bước 9: M11 dạng bảng, form mở trang riêng như điện thoại; khung ghép để bước 10 sau khi thử điện thoại thật | Bảng, form trang riêng |
| 4 | T5: công tắc Theo dõi tồn kho ở M11 | Ẩn đến giai đoạn 3 (M24 chưa có) | Ẩn đến giai đoạn 3 (T35) |

## 7. Các bước, mỗi bước commit riêng

| Bước | Làm | Kiểm tra |
|---|---|---|
| 9a | Kế hoạch này; từ vựng: mã lỗi, việc nhật ký (📝) | |
| 9b | `MoneyRounding`, `ProductPricing`, bộ ví dụ chung (✨) | Test từ `money-examples.json`; dùng `Math.Round` ở chỗ khác vẫn lỗi |
| 9c | React `calculations/` giá sau giảm (✨) | Vitest đọc cùng file ví dụ |
| 9d | Ràng buộc CHECK mới, migration (🗃️) | Test PostgreSQL thật: giảm lớn hơn giá bị chặn |
| 9e | Miền và use case sản phẩm, API (✨) | Thêm, sửa, ngừng bán, bán lại, xoá; mã SP liên tục; số lẻ, nhập giá khi bán; thêm sản phẩm song song xoá thư mục không ra lỗi 500; thu ngân 403; có nhật ký |
| 9f | React M11 danh sách, form; M10 bấm dòng mở M11 (✨) | Test React; 360 px, 1.200 px, chữ 130% |
| 9g | Nhật ký hiện chữ tiếng Việt cho việc sản phẩm (💄) | |
| 9h | Thử trên bộ thử: tạo 8 thư mục và sản phẩm mẫu; cập nhật `PROGRESS.md`, `CLAUDE.md` (📝) | |

Review bằng agent để bước 10 (rà giai đoạn), theo `CLAUDE.md`.
