# Rà soát giai đoạn 3 (Sổ quỹ, công nợ, kho)

Ngày 06/12/2026. Phạm vi: toàn bộ thay đổi từ commit `fb1a9df` (trước giai đoạn 3), theo [kế hoạch](2026-12-06-ke-hoach-giai-doan-3.md), bước 12.

## Cách làm

Gọi song song 5 agent: `code-reviewer`, `security-auditor`, `business-rules-reviewer`, `database-reviewer`, `ui-reviewer`. Mỗi nhận xét được đối chiếu với code và tài liệu trước khi sửa. Lỗi tiền, nợ, khoá: viết test tái hiện trước (test đỏ rồi mới sửa).

Không có lỗi mức Nghiêm trọng. Agent đã tính lại và xác nhận đúng: ví dụ 6.3, 6.4, 6.5, 6.6, N29, NT26; thu nợ cũ nhất trước, tiền thối; thứ tự khoá ở 8 use case; một transaction; chống ghi trùng; quyền theo bảng 2.2 ở mọi endpoint mới.

## Đã sửa (mỗi việc một commit)

| Lỗi | Agent | Commit |
|---|---|---|
| Thu nợ đọc danh sách hoá đơn còn nợ trước khi khoá: huỷ phiếu thu nợ cùng lúc thì bỏ qua hoá đơn cũ nhất, tiền mặt thối nhầm. Nay đọc lại sau khi khoá khách, có hoá đơn mới thì báo `DEBT_EXCEEDED` để M22 tải lại | database (TB) | `beb4757` |
| Hình thức chỉ dùng để thu nợ vẫn đổi loại được (tiền mặt sang chuyển khoản) | database (TB) | `97aef3b` |
| Thu ngân nhận phải trả, ghi nợ của hoá đơn nợ ngày trước qua API chi tiết khách (bảng 2.2 chỉ cho mã, ngày, còn nợ). M21 không mở hoá đơn đó cho thu ngân | security (TB) | `afb2a6e` |
| Danh sách khách, tồn kho, lịch sử nhập xuất, sổ quỹ: trang quá lớn lỗi 500; từ khoá không giới hạn. Nay chung giới hạn 100.000 trang, 100 ký tự | security, database | `a265d8e` |
| Màn huỷ hoá đơn không hiện tiền thu nợ sẽ hoàn (ví dụ 6.5: báo 500.000đ, sổ trừ 1.100.000đ) | business-rules (Cao) | `bd5097f` |
| M07 không ghi "Còn nợ"; M09 không có số còn nợ, hoá đơn đã hết nợ vẫn có nút Thu nợ | ui (Cao, TB) | `afd8b75` |
| M22: hoá đơn đang chọn vừa hết nợ thì vẫn cho thu, "Trừ nợ 0đ" và thối toàn bộ | code-reviewer (TB) | `e01f407` |
| Xem trước thu nợ nằm ngoài `calculations/`, dùng `number` | code-reviewer, business-rules | `45110b6` |
| Nút Tạo phiếu M12 bị menu dưới che; Lưu phiếu M14, M24 không cố định; bảng huỷ đóng được khi đang gửi; nút Huỷ phiếu thu nợ chưa kiểu nguy hiểm; giá trị tồn âm chưa đỏ; câu tồn âm M03; ô giá vốn chỉ xem; nút theo dõi kho không đổi chữ khi gửi | ui | `7533e17` |
| Mất mạng vẫn gửi phiếu quỹ, thu nợ, phiếu kho rồi báo "Chưa rõ đã lưu" | ui (TB) | `546ca54` |
| M14: đổi từ Chuyển quỹ sang Chi vẫn kiểm ngày bắt đầu của quỹ nhận cũ | code-reviewer | `c60a1c5` |
| Chú thích lỗi thời; nhận số "phòng khi" ở `STOCK_CHANGED` | code-reviewer | `650ffef` |
| M06 chọn khách nợ: thiếu trạng thái tải, trống; cho chọn khách thiếu cả số điện thoại lẫn biển số | ui (TB) | `af501c4` |
| Migration `TightenDebtReceiptChangeAndStockMovementIndex`: CHECK tiền mặt không thối phải giữ đúng tiền khách đưa; chỉ mục `(product_id, id)` cho lịch sử nhập xuất. Chưa chạy trên bộ thử | database | `3f885a9` |

## Không sửa, có lý do

- **Ba form có mã chống trùng lặp code** (`useMutation` + `sendUntilKnown`, `SaveError`, `savingLabel`): đúng là lặp, nhưng sửa là gom code giao diện, không đổi hành vi. Để khi sửa một trong ba form lần sau. M22 thiếu nhánh "Xem phiếu đã lưu" khi `IDEMPOTENCY_KEY_REUSED` làm cùng lúc.
- **Sau `IDEMPOTENCY_KEY_REUSED` form giữ mã cũ**: chỉ xảy ra khi app gửi khác nội dung cùng mã (lỗi app), người dùng rời trang là có mã mới. Để cùng việc trên.
- **Gửi lại thu nợ tiền mặt kèm `fundId` bị từ chối nhầm**: React luôn gửi `null` với tiền mặt; chỉ app lạ mới gặp.
- **Bước 6 kiểm "cho phép nợ" trước "đã trả đủ"**: chỉ khác câu báo, không sai tiền.
- **Chỉ mục riêng phần cho lọc "Đang nợ" ở M21**: ước tính vài chục ms với 50.000 hoá đơn, dưới mục tiêu 2 giây. Xem lại khi rà tốc độ.
- **"Cập nhật lúc" ở M12, M13 khi dữ liệu cũ**: thuộc việc chung "mất mạng ở các màn" đã có trong Việc tiếp theo.
- **Focus rơi về `body` sau khi huỷ phiếu, bật/tắt theo dõi kho**: làm cùng việc `useFieldErrors` cho bảng trượt.
- **Nút hình thức tên dài ở 360 px chữ 130%**: cần mở app để xác nhận; ghi vào lần thử điện thoại thật.
- **M22 thiếu nút "Thêm tài khoản" cho chủ tiệm**: M20 đã có; ít gặp.
- **Thứ tự các phần ở M22 khác wireframe** (Trừ vào → Hình thức → Số tiền): đổi "Trừ vào" điền lại số tiền nên để trước hợp lý hơn. Lệch có chủ ý.
- **Hai hàm gần trùng ở `ProductAdministrationService`, thứ tự thành viên `FundEntry`, đổi kiểu qua lại ở `CashbookBalanceService`, đường dẫn `/products` ghi cứng**: không sai, không đáng sửa riêng.

## Câu hỏi cho người dùng

Người dùng trả lời ngày 06/12/2026: (1) để giai đoạn 4; (2) giữ tồn 5, đã sửa theo tài liệu 1.24 (T47); (3) giữ, ghi vào tài liệu 1.24 (T48); (4) đúng ý, giữ như hiện tại.

1. **M08 phần nợ**: wireframe M08 có dòng "Còn nợ" chữ đỏ, bộ lọc "Còn nợ" và tổng "Trong đó còn nợ". Kế hoạch giai đoạn 3 không ghi M08. Làm ngay hay để giai đoạn 4?
2. **Kho, tắt rồi bật lại theo dõi**: huỷ hoá đơn hay phiếu nhập của lần theo dõi trước thì hiện vẫn cộng, trừ vào tồn của lần theo dõi mới. Ví dụ: tồn 10, bán 2, kiểm kho về 0, tắt, bật, tồn ban đầu 5, huỷ hoá đơn cũ thì tồn thành 7. Có chỉ tính biến động từ lần bật gần nhất (để tồn giữ 5, giống NT26) không?
3. **Huỷ phiếu nhập khi hàng đang tắt theo dõi**: hiện bỏ qua kho, vẫn huỷ phiếu chi đi kèm (giống 6.6 quy tắc 4 với huỷ bán). Xác nhận cách này?
4. **Huỷ hoá đơn bán trước khi nhập tồn ban đầu (N29)**: bán 2 lít lúc giá vốn 0, nhập tồn ban đầu 10 lít giá 200.000đ, rồi huỷ hoá đơn. Hiện tồn thành 12, giá vốn kéo xuống 166.666,6667đ. Có đúng ý, hay huỷ trường hợp này không cộng kho như NT26?

## Kết quả

720 test máy chủ, 430 test React qua; lint, kiểu, định dạng, build qua. Chưa mở trên trình duyệt hay điện thoại thật; chưa chạy migration mới trên bộ thử.
