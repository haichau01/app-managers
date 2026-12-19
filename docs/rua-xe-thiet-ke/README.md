# Thiết kế màn hình module rửa xe

Bản lưu ngày 18/12/2026 của bản thiết kế "Rửa xe · Thiết kế màn hình" (người dùng cho sửa code theo bản này 18/12/2026).

- Bản xem được: https://claude.ai/artifact/1vVYnYMiq5MqEfXxXD2FbM (chỉ chủ tài khoản mở được).
- Các file `.dc.html` là mã nguồn từng màn. Chúng cần công cụ thiết kế để hiện đúng (dòng `support.js`), mở thẳng bằng trình duyệt sẽ thiếu kiểu chữ và bố cục.
- `canvas.json` ghi vị trí, tên các màn trên bản thiết kế.
- Nghiệp vụ, mã màn (M01–M25) theo `tai-lieu-thiet-ke/03-man-hinh-va-giao-dien.md` (phiên bản 1.43).
- Số liệu, tên khách, biển số là dữ liệu mẫu, không phải dữ liệu thật.
- Phong cách theo bản phòng trọ ở `docs/phong-tro-thiet-ke/`.

| Nhóm | File |
|---|---|
| Điện thoại M02 Tổng quan, trang Thêm | `Main`, `PMore` |
| Điện thoại M01, M03–M25 | `P01`, `P03`–`P25`; `P11F` thêm hàng hoá |
| Vạch trước tên trang (19/12/2026): chọn cách A | `TitleA`, `TitleAPhone` |
| Phòng trọ dùng nút chuyển phần như rửa xe (19/12/2026) | `RentalMenu`, `RentalPhone` |
| M26 Sao lưu dữ liệu (19/12/2026, chờ duyệt) | `P26More`, `P26`, `P26Load`, `P26Result`, `P26Confirm`, `P26Done`; `D26`, `D26Result` |
| Máy tính M01–M25 | `D01`–`D25`; `D03` gồm M03 và M04; M16 giống M15 nên không vẽ riêng |
