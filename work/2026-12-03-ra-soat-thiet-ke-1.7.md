# Nhật ký: rà soát thiết kế, phiên bản 1.6 → 1.7

Ngày 03/12/2026. Tài liệu gốc: [mục lục](../tai-lieu-thiet-ke/00-MUC-LUC.md).

## Đã sửa

| # | Vấn đề ở bản 1.6 | Cách sửa | Nơi sửa |
|---|---|---|---|
| 1 | Phiếu thu/chi/chuyển quỹ thủ công không có mã chống trùng | Thêm `ma_chong_trung`; mở rộng NT19 | M14, 9.3, 16.2, F27, F28 |
| 2 | Đơn ghi nợ mất mạng khi đang gửi: không rõ kết quả | Trạng thái Chờ xác nhận trên máy, giữ nguyên mã (N27, NT24) | 4.3, 4.10, M06, M25, mục 12 |
| 3 | Người bán bị khoá thì đơn chờ bị kẹt | Chủ tiệm Gửi hộ, đơn vào Chờ xử lý (N26, NT25) | 2.2, 4.10, M25, mục 12 |
| 4 | Mốc "lần kết nối gần nhất" không rõ | Lấy lần kết nối trước lúc bán, lưu kèm trong đơn | 4.10, 9.3, 16.2 |
| 5 | Huỷ hoá đơn cũ cộng kho số hàng chưa từng trừ | Chỉ hoàn theo biến động `BAN` của chính đơn đó (NT26) | 4.9, 6.6, mục 12 |
| 6 | Lỡ bán trước thì không nhập được tồn ban đầu | Nhập số đếm thực tế, một lần cho mỗi lần bật theo dõi (N29) | 4.9, 6.6, M24, 9.3, F46 |
| 7 | Đơn vướng lệch tiền chưa có cách ghi | Dư: thu khác. Thiếu: giảm giá cả đơn. Phần ghi nợ giữ nguyên (N24) | 4.10, M25, 9.3 |
| 8 | Gửi lại đơn vướng đã xử lý chưa được nhận ra | Thêm bước 1 tra Đơn chờ xử lý; tổng cộng 7 bước | 4.3 |
| 9 | 16.2 và trường hợp 24 mâu thuẫn về đăng xuất | Tách chủ động đăng xuất và phiên hết hạn (N28) | 3.3, mục 12, 16.2 |
| 10 | Thiếu bảng bộ đếm, thiết bị, cột tên bỏ dấu | Thêm `bo_dem`, `thiet_bi`, `ten_khong_dau` | 9.2, 9.3 |
| 11 | Nhật ký thiếu công nợ, kho, đơn ngoại tuyến | Thêm 3 nhóm | 11.5 |
| 12 | Không có cách sửa khách hàng | Cả hai vai trò được sửa; "Cho phép nợ" chỉ chủ tiệm (N25) | 2.2, M21, F40 |
| 13 | Chia phần lệch giảm giá có thể ra số âm | Chia từng 1đ cho nhiều dòng; thêm ví dụ | 6.1, 6.2 |
| 14 | 15.1 và trang chủ tiệm nói khác nhau về X1, X2 | Đổi 15.1 thành "Bổ sung khi có" | 15.1, 13.1 |

Sửa kèm: bước xoá dữ liệu thử (4.7) xoá thêm đơn chờ xử lý và yêu cầu mọi điện thoại đồng bộ, đăng xuất trước; hai subagent `business-rules-reviewer` và `test-engineer` dùng đúng 7 bước và NT01–NT26.

## Còn chờ chủ tiệm

- N30 (đơn ghi giấy tính doanh thu ngày nào): trả lời ở [Trang chủ tiệm duyệt](../tai-lieu-thiet-ke/00-CHU-TIEM-DUYET.md), phần B.
- X1, X2 (thời hạn): bổ sung khi có. X4–X11: trước khi dùng thật.

## Việc tiếp theo

1. Trả lời N30.
2. Tạo `CLAUDE.md`, chạy `git init`.
3. Dùng `system-architect` đề xuất cấu trúc solution cho giai đoạn 1.

## Cập nhật 1.8, cùng ngày

Chủ tiệm trả lời, nguyên văn: "N20–N22: save tự động vào cache sau khi có mạng tự động update, nếu cup điện người dùng sẽ tự viết thông tin giấy sau đó update thủ công bằng tay, N24–N29 tương tự N20–N22".

- **Cách hiểu:** đồng ý cả hai nhóm. N24–N29 giữ chi tiết như đề xuất. Ghi nợ khi mất mạng vẫn không có, vì N20 không được yêu cầu đổi.
- **Đã thêm vào mục 4.10:** quy tắc tự lưu; 6 bước ghi giấy và nhập tay. Thêm trường hợp 41 ở mục 12.
- **Phát sinh:** N30.
