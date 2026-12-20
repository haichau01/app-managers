# Lịch sử phiên bản

Ghi những thay đổi mà người dùng hoặc người quản trị cần biết, bản mới nhất ở trên. Mỗi phiên bản có một thẻ Git cùng số, ví dụ `v1.0.0`. Cách phát hành ở [quy ước code](docs/code-conventions.md#7-phát-hành-phiên-bản).

## 1.0.0 (20/12/2026)

Bản đầu tiên.

### Có gì

- **Rửa xe:** bán hàng, thanh toán kết hợp nhiều hình thức, đơn lưu tạm, huỷ và tạo lại hoá đơn, khách nợ, hàng hoá, kho và giá vốn, sổ quỹ, báo cáo ba cấp, xuất Excel và in.
- **Bán khi mất mạng:** đơn lưu trên điện thoại và tự gửi khi có mạng.
- **Phòng trọ:** nhiều nhà trọ tách riêng, khách thuê, hợp đồng, tiền cọc, chốt điện nước, hoá đơn tháng, thu tiền, trả phòng, sổ quỹ, báo cáo.
- **Quản trị:** bốn vai trò, nhật ký, sao lưu tự động lên Cloudflare R2, tải và nạp bản sao lưu trong app.
- **Cài đặt:** máy Windows tại tiệm hoặc VPS, CPU x86-64 hoặc ARM.

### Cài mới hoặc nâng cấp

- Cài mới theo hướng dẫn trong [README](README.md).
- Đang chạy bản trước 1.0.0: phải chạy `migrate`. Chưa chạy thì nút nạp bản sao lưu không dùng được.

### Giới hạn đã biết

- Phần phòng trọ cần có mạng.
- Người biết tên đăng nhập của người khác có thể làm tài khoản đó bị khoá tạm 15 phút bằng cách nhập sai liên tục.
- Lưu tạm và thanh toán chưa được ghi vào nhật ký; thông tin người tạo, người thu vẫn có ở từng đơn.
- Đi từ màn tạo đơn sang Danh mục, Hàng hoá rồi quay lại thì mất tab danh mục đang chọn.
- `npm run dev` có thể chặn thao tác ghi với lỗi `ORIGIN_NOT_ALLOWED`; chỉ ảnh hưởng lúc lập trình.
- Chưa chạy thử với Cloudflare R2 thật và trên đủ loại điện thoại. Xem [biên bản nghiệm thu](docs/acceptance/acceptance-report.md).
