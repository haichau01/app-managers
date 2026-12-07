# Rà soát giai đoạn 4 (Báo cáo, xuất file, bán khi mất mạng)

Ngày 07/12/2026. Phạm vi: toàn bộ thay đổi của giai đoạn 4, theo [kế hoạch](2026-12-07-ke-hoach-giai-doan-4.md), bước B6.

## Cách làm

Gọi song song 5 agent: `code-reviewer`, `security-auditor`, `business-rules-reviewer`, `database-reviewer`, `ui-reviewer`. Mỗi nhận xét được đối chiếu với code và tài liệu trước khi sửa. Sửa phần tiền, khoá, giờ thì thêm test với PostgreSQL thật.

## Đã sửa (mỗi nhóm một commit)

| Lỗi | Agent | Commit |
|---|---|---|
| Thư mục con đã chuyển sang cha khác: M15 tách đúng theo cha lúc bán, nhưng M16, M17 mở từ dòng con gộp cả hai phần, nên tổng lệch M15. Nay dòng con gửi kèm thư mục cha (`parentCategoryId`, tham số `parent` trên địa chỉ trang) | code-reviewer | `4b0a140` |
| Đơn ngoại tuyến trừ kho theo giờ bán; mục 4.10 quy tắc 3 trừ lúc đồng bộ | business-rules | `8bc86b8` |
| Gửi lại cùng lúc có thể tạo cả hoá đơn lẫn đơn chờ: nay kiểm tra và ghi trong một transaction, dưới khoá mã chống trùng của đơn | database | `77f51b4` |
| Giờ bán, giờ kết nối kèm múi `+07:00` chưa đổi sang UTC trước khi lưu | database | `77f51b4` |
| Đơn chờ lưu "máy chủ tính" bằng 0 khi lỗi không phải lệch tiền: nay tính lại theo giá lúc bán | business-rules, code-reviewer | `77f51b4` |
| Chủ tiệm ghi đơn chờ được với giờ bán ở tương lai: nay báo `SOLD_AT_IN_FUTURE` (máy chủ) và chặn trước ở bảng ghi (React) | business-rules, code-reviewer, ui | `77f51b4`, `a3582c5` |
| API nhận đơn ngoại tuyến không giới hạn kích thước: nay tối đa 64 KB | security | `77f51b4` |
| Truy vấn chỉ đọc còn theo dõi thực thể | database | `77f51b4` |
| Đăng xuất xong vẫn còn bản sao người đăng nhập trên máy đến khi trang nạp lại | security | `9b18e0d` |
| Trang in dùng `<style>` trong trang, bị CSP `style-src 'self'` chặn, nên báo cáo ngang in ra dọc | security | `9b18e0d` |
| Chủ tiệm "Gửi hộ" được đơn ghi nợ chưa rõ kết quả, đưa nhầm vào đơn chờ | security, business-rules | `a3582c5` |
| Tự đồng bộ mỗi phút gửi lại đơn đã lỗi và tải lại màn vô ích; lỗi chạy ngầm thành lỗi không bắt | code-reviewer | `a3582c5` |
| Thu ngân không biết còn đơn của người khác trên máy | ui | `a3582c5` |
| Bảng ghi đơn chờ: giờ bán trống, chưa có tài khoản nhận tiền | ui | `a3582c5` |
| Dòng tổng chưa nền `#FFF8E1` (mục 8.4); lợi nhuận âm chưa đỏ; dải ngoại tuyến chỉ chạm được chữ số đơn; M02 mất nút Tạo đơn hàng khi không tải được; màn lưu trên máy thiếu "Về Tổng quan"; tab Chờ xử lý thiếu dòng tổng | ui | `956a9bc` |

## Không sửa, có lý do

- **Thứ tự khoá trong ghi đơn chờ** (database, code-reviewer): khoá đơn chờ trước rồi mới tới đơn, khách, sản phẩm. Không tìm thấy vòng khoá thật với luồng khác. Deadlock nếu có thì `RunInTransactionAsync` tự chạy lại.
- **Tiêu đề bảng báo cáo dính khi cuộn** (ui): cần trình duyệt thật để xem. Ghi vào lần thử điện thoại thật.
- **"Cập nhật lúc" trên dữ liệu cũ** (ui): thuộc việc chung "mất mạng ở các màn" đã có trong Việc tiếp theo.
- **Các điểm nhỏ về trợ năng và cách viết** (code-reviewer 7–18): đặt tên, tách hàm, `SingleOrDefault` ở `CategoryReportBuilder`. Không đổi hành vi; để khi sửa các file đó lần sau.

## Câu hỏi cho chủ tiệm và người dùng

1. Đơn có ghi nợ mà chủ tiệm gửi hộ (người bán đã nghỉ, không đăng nhập lại) thì xử lý thế nào? Hiện chỉ người bán gửi lại được.
2. Khi ghi đơn chờ, chủ tiệm được chọn giờ bán trong khoảng nào? Hiện chỉ chặn giờ ở tương lai (lệch quá 1 phút).
3. "Chờ quá 24 giờ" và "giờ bán cũ hơn 7 ngày" đang so với giờ máy chủ lúc nhận đơn. Hiểu như vậy có đúng không?
4. Thu ngân có thể sửa app để gửi giờ bán lùi về trước (trong 7 ngày, sau lần kết nối cuối). Đề xuất: máy chủ lưu lần cuối mỗi máy hỏi `/sync-info` và dùng làm mốc. Có làm không?
5. Nguyên văn đơn điện thoại gửi đang giữ cả trường lạ. Có cần bỏ trường lạ trước khi lưu không?

## Chưa kiểm tra

- Điện thoại thật, máy in, trình duyệt thật (NT21–NT25 bằng tay, in A4 ngang).
- Hai máy gửi cùng lúc một đơn: chưa có test chạy song song thật; khoá đã có và đã đọc lại code.
- Giới hạn 64 KB trên Kestrel thật: test chạy qua TestServer, nơi giới hạn của ASP.NET không áp dụng, nên kiểm bằng phần đếm độ dài trong code.
