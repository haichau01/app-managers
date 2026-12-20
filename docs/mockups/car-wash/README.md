# Thiết kế màn hình module rửa xe

Bản vẽ để tham khảo khi sửa giao diện. App không dùng các file này lúc chạy; app và bản vẽ khác nhau thì theo app.

- Các file `.dc.html` là mã nguồn từng màn. Chúng cần công cụ thiết kế để hiện đúng (dòng `support.js`), mở thẳng bằng trình duyệt sẽ thiếu kiểu chữ và bố cục.
- `canvas.json` ghi vị trí, tên các màn trên bản thiết kế.
- M01–M26 là mã màn hình, cũng được ghi trong chú thích của code.
- Tên khách, biển số, số liệu đều là dữ liệu mẫu.

| Nhóm | File |
|---|---|
| Điện thoại M02 Tổng quan, trang Thêm | `Main`, `PMore` |
| Điện thoại M01, M03–M25 | `P01`, `P03`–`P25`; `P11F` thêm hàng hoá |
| Kiểu tên trang | `TitleA`, `TitleAPhone` |
| Nút chuyển giữa rửa xe và phòng trọ | `RentalMenu`, `RentalPhone` |
| M26 Sao lưu dữ liệu | `P26More`, `P26`, `P26Load`, `P26Result`, `P26Confirm`, `P26Done`; `D26`, `D26Result` |
| Máy tính M01–M25 | `D01`–`D25`; `D03` gồm M03 và M04; M16 giống M15 nên không vẽ riêng |
