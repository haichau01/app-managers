# Thiết kế màn hình module phòng trọ

Bản vẽ để tham khảo khi sửa giao diện. App không dùng các file này lúc chạy; app và bản vẽ khác nhau thì theo app.

- Các file `.dc.html` là mã nguồn từng màn. Chúng cần công cụ thiết kế để hiện đúng (dòng `support.js`), mở thẳng bằng trình duyệt sẽ thiếu kiểu chữ và bố cục.
- `canvas.json` ghi vị trí, tên các màn trên bản thiết kế.
- PM01–PM16 là mã màn hình, cũng được ghi trong chú thích của code.
- Tên người, số liệu, mật khẩu trong bản vẽ đều là dữ liệu mẫu.

| Nhóm | File |
|---|---|
| PM14 Quản trị phòng trọ (cấp cao nhất) | `Main`, `Managers`, `Logs`, `Phone`, `PhoneManagers`, `PhoneConfirm` |
| PM16 Quản trị khu | `AreaAdmin`, `AreaAdminPhone` |
| Điện thoại PM01–PM15 | `P01`–`P15`, `P10Pay` |
| Máy tính PM01–PM15 | `D01`–`D15`, `D10Pay`; `D13` báo cáo tổng các khu (cấp cao nhất), `D13Area` báo cáo của quản lý khu |
