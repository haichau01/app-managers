# Thiết kế màn hình module phòng trọ

Bản lưu ngày 12/12/2026 của bản thiết kế "Phòng trọ · Thiết kế màn hình" (chủ tiệm duyệt 12/12/2026).

- Bản xem được: https://claude.ai/artifact/BJWXDtc2QMiXmVs3zuzNbq (chỉ chủ tài khoản mở được).
- Các file `.dc.html` là mã nguồn từng màn. Chúng cần công cụ thiết kế để hiện đúng (dòng `support.js`), mở thẳng bằng trình duyệt sẽ thiếu kiểu chữ và bố cục.
- `canvas.json` ghi vị trí, tên các màn trên bản thiết kế.
- Nghiệp vụ, mã màn (PM01–PM16) theo `tai-lieu-thiet-ke/07-phong-tro.md` và kế hoạch module phòng trọ trong `docs/ghi-chep/`.
- Số liệu, tên người là dữ liệu mẫu theo ví dụ mục 17.6, không phải dữ liệu thật. Mật khẩu trong form thêm quản lý khu cũng là giá trị mẫu.

| Nhóm | File |
|---|---|
| PM14 Quản trị phòng trọ (cấp cao nhất) | `Main`, `Managers`, `Logs`, `Phone`, `PhoneManagers`, `PhoneConfirm` |
| PM16 Quản trị khu | `AreaAdmin`, `AreaAdminPhone` |
| Điện thoại PM01–PM15 | `P01`–`P15`, `P10Pay` |
| Máy tính PM01–PM15 | `D01`–`D15`, `D10Pay`; `D13` báo cáo tổng các khu (cấp cao nhất), `D13Area` báo cáo của quản lý khu |
