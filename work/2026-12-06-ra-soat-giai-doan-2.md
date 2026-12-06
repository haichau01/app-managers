# Rà soát giai đoạn 2 (Bán hàng)

Ngày 06/12/2026. Phạm vi: toàn bộ thay đổi từ commit `819cb8e` (trước giai đoạn 2), theo [kế hoạch](2026-12-06-ke-hoach-giai-doan-2.md).

## Cách làm

Gọi song song 5 agent: `code-reviewer`, `security-auditor`, `business-rules-reviewer`, `database-reviewer`, `ui-reviewer`. Mỗi nhận xét được đối chiếu với code và tài liệu thiết kế trước khi sửa. Lỗi tiền, khoá: viết test tái hiện trước.

Không có lỗi mức Nghiêm trọng. Phần tính tiền (ví dụ 6.2, 6.4), tiền thối, phiếu thu, phiếu chi hoàn, chống trùng, thứ tự khoá, transaction, quyền theo bảng 2.2 đều được agent tính lại và xác nhận đúng.

## Đã sửa (mỗi việc một commit)

| Lỗi | Agent | Commit |
|---|---|---|
| Sửa đơn giá dòng "nhập giá khi bán" đã lưu tạm bị máy chủ giữ giá cũ; thanh toán luôn báo `AMOUNT_MISMATCH` | business-rules (Cao) | `7e2abae` |
| Lần Lưu tạm đầu mất phản hồi thì kẹt ở "Đơn đã thay đổi", Tải lại không làm gì. Lỗi xung đột nay kèm id đơn | business-rules, code-reviewer | `708f54c` |
| Checkout không giới hạn số khoản thanh toán; trang quá lớn, ngày quá xa gây lỗi 500 | security, database | `03c2be1` |
| Đổi loại hình thức chạy đua với thanh toán đang dùng nó (khoá `FOR KEY SHARE` / `FOR UPDATE`, test PostgreSQL thật) | database (Trung bình) | `abe8a6d` |
| Migration: CHECK hình thức tiền mặt phải có quỹ; chỉ mục cho tab Đang chờ | database | `5e94004` |
| Gom tên nhật ký vào `SalesAudit`; chú thích chéo hai chỗ giữ quy tắc thu ngân xem đơn | code-reviewer | `1eb7bb0` |
| Huỷ và tạo lại thay đơn đang nhập mà không báo; thiếu câu doanh thu chuyển ngày (trường hợp 26) | cả 4 agent | `89ac40f` |
| Lỗi đọc/ghi IndexedDB bị bỏ qua: kẹt "Đang mở đơn", đơn mất mà không báo | code-reviewer (Cao) | `840ea02` |
| M05 mọi lỗi giảm giá đều báo "Giá mới cao hơn đơn giá" | 3 agent | `4b53b73` |
| Mở đơn lưu tạm mà máy khác đã thu/huỷ vẫn nạp vào giỏ | code-reviewer | `d4cc50a` |
| Đăng xuất không hỏi (N28) và để lại đơn có thông tin khách trên máy | security (Trung bình) | `98500f9` |
| Giao diện: vỡ ở 360 px chữ 130%, dải Hoàn tác che nút Thanh toán, M03 hai cột từ 768 px, hai nút chính, Lưu tạm khi mất mạng, nút quay lại lúc đang gửi thanh toán, focus ra ngoài bảng trượt, nút huỷ sát nút chính, M07 với hoá đơn đã huỷ | ui-reviewer | `ef12cef` |
| Ô tìm M08 tự viết hẹn giờ; action `savedOnServer` không dùng | code-reviewer | `c5c0239` |

## Không sửa, có lý do

- **Thanh toán không khoá quỹ** (ngừng dùng tài khoản đúng lúc thu): tiền vẫn ghi đúng vào một quỹ có thật, số dư đúng. Chấp nhận, ghi ở mục 5 [thiết kế source base](2026-12-04-thiet-ke-source-base.md).
- **403 với đơn không được xem, 404 với đơn không có**: chỉ lộ id có tồn tại, không lộ nội dung; id tăng dần nên không có gì để giấu. Chấp nhận.
- **Hai bản huỷ đơn lưu tạm** (M04 và M09): gộp được nhưng không sai; để khi sửa M04 lần sau.
- **Hàm đổi trạng thái trả `bool` bị bỏ qua** (`CustomerService`, `PaymentMethodAdministrationService`), **factory phiếu quỹ giống nhau**: không sai, tài liệu đã chốt factory theo loại.
- **Lỗi nhập ở bảng trượt chưa đưa focus về ô lỗi** đầu tiên: câu lỗi đã hiện ngay dưới ô có `aria-describedby`. Làm cùng việc dùng `useFieldErrors` cho mọi bảng trượt.
- **M08 tải thêm lỗi chưa có câu báo, chưa ghi "Cập nhật lúc"**: thuộc việc chung "mất mạng ở các màn" đã có trong Việc tiếp theo.
- **Dòng sản phẩm M03 thiếu ảnh và nhãn "Giảm 10%"**: ảnh sản phẩm chưa có trong giai đoạn 1; nhãn để khi chủ tiệm duyệt giao diện (G0).
- **Sắp xếp thứ tự hình thức thanh toán**: đã ghi "để sau" khi làm máy chủ.
- **Cảnh báo "quỹ sẽ âm" khi huỷ**: cần số dư, giai đoạn 3.
- **Kích thước file JS trên 500 kB** (cảnh báo của Vite): xem lại khi rà tốc độ trước khi phát hành.

## Câu hỏi cho người dùng

Đã trả lời 06/12/2026, xem [kế hoạch giai đoạn 3](2026-12-06-ke-hoach-giai-doan-3.md#1-quyết-định-của-người-dùng-06122026): Q1 làm ở giai đoạn 3; Q2 chia trang; Q3 bắt người bán sửa; Q4 cho đổi.

1. **M21 trùng số điện thoại**: tài liệu nói "trùng thì cảnh báo". Máy chủ chưa có API kiểm tra trùng. Làm ở giai đoạn 3 cùng phần nợ, hay làm ngay?
2. **Danh sách khách trả về toàn bộ** cho cả thu ngân, không chia trang. Có cần chia trang hoặc bắt nhập từ khoá tối thiểu (11.3: thông tin khách chỉ để phục vụ đơn)?
3. **Huỷ và tạo lại khi sản phẩm đã tắt số lượng lẻ**: đơn mới chép số lượng 5,5 nhưng thanh toán bị từ chối. Giữ số lượng lẻ cũ cho đơn tạo lại, hay bắt người bán sửa?
4. **Tài khoản app chọn ở M06 được ưu tiên hơn tài khoản riêng của hình thức** (ví dụ "Quẹt thẻ" gắn tài khoản B, người bán chọn A thì tiền vào A). Có cho đổi không, hay khoá theo hình thức?

## Chưa kiểm tra

- Chưa mở giao diện trên trình duyệt hay điện thoại thật; các lỗi bố cục ở 360 px và chữ 130% sửa theo đọc code và test jsdom.
- Chưa chạy `EXPLAIN ANALYZE` cho ba tab M08 với nhiều đơn.
- Vitest đôi lúc báo mọi file "failed to find the current suite" ngay sau khi sửa file, chạy lại thì qua. Nghi do tiến trình test khác (tiện ích Vitest của VS Code) dùng chung bộ đệm `node_modules/.vite`; chưa xác định chắc.
