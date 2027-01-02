# Hướng dẫn cấp cao nhất

Cấp cao nhất làm được mọi việc của [chủ tiệm](owner.md) và [quản lý nhà trọ](rental-manager.md). Cả hệ thống chỉ có **một** tài khoản này. Người khác cũng cần toàn quyền thì tạo cho họ tài khoản vai trò **Quản trị**, làm được mọi việc trong trang này.

Không ai trong app đặt lại được mật khẩu cho bạn. Cất mật khẩu cẩn thận; quên thì phải nhờ người quản trị máy chủ.

## Tài khoản của tiệm

**Rửa xe → Cài đặt → Người dùng:** tạo người quản trị, chủ tiệm (quản lý rửa xe) và thu ngân, đổi vai trò, đặt lại mật khẩu cho chủ tiệm, khoá tài khoản.

## Nhà trọ và người quản lý

**Nhà trọ → Thêm → Tất cả nhà trọ:**

| Việc | Lưu ý |
|---|---|
| Thêm nhà trọ | Mã ngắn nằm trong mã phiếu và **không đổi được** sau khi tạo |
| Thêm quản lý nhà trọ | Mỗi người chỉ quản lý một nhà trọ |
| Giao nhà trọ cho chủ tiệm | Chủ tiệm dùng được cả rửa xe và nhà trọ đó |
| Đổi nhà trọ, khoá, đặt lại mật khẩu | Người quản lý bị đăng xuất khỏi mọi máy |
| Bật bảo trì | Người quản lý chỉ xem được, không ghi. Nhà trọ khác không bị ảnh hưởng |

Bạn cũng chuyển được tiền giữa hai nhà trọ, xem **Báo cáo tất cả nhà trọ**, và xoá ảnh CCCD của khách cũ. Nên xoá ảnh khi không còn cần.

## Xoá phòng, hàng hoá, nhà trọ

**Phòng, hàng hoá:** chưa có dữ liệu thì xoá hoàn toàn. Đã có thì app chỉ ẩn đi; hoá đơn, sổ quỹ, báo cáo cũ giữ nguyên.

**Nhà trọ:** biến khỏi app cùng mọi số liệu, kể cả báo cáo các tháng cũ. App không chặn khi còn người thuê, nợ, cọc hay tiền trong quỹ. Nhà trọ khác không bị ảnh hưởng.

| Xoá | Ở đâu | Cần làm trước |
|---|---|---|
| Hàng hoá | Đầu trang của hàng hoá | Tồn kho về 0, nếu có theo dõi kho |
| Phòng | Đầu trang của phòng | Trả phòng, thu hết nợ, trả hết cọc |
| Nhà trọ | Đầu trang **Cài đặt nhà trọ** | Gõ lại mã nhà trọ để xác nhận |

Người quản lý của nhà trọ đã xoá không vào được nhà trọ nào, ghi "Chưa giao nhà trọ" trong danh sách; bấm **Giao nhà trọ** để giao nhà trọ khác.

### Lấy lại khi xoá nhầm

Mở **Tất cả nhà trọ → Thùng rác**, bấm **Khôi phục**.

## Xoá và khôi phục hoá đơn

Mở hoá đơn (rửa xe hoặc nhà trọ), bấm **Xoá hoá đơn**, gõ lại mã. App trừ doanh thu, phiếu quỹ và nợ của hoá đơn ở đúng ngày cũ; rửa xe thì hàng trở lại kho.

- Chỉ dùng cho hoá đơn nhập thử hoặc ghi nhầm. Trả lại tiền thật cho khách thì dùng **Huỷ**.
- Báo cáo đã in hoặc xuất trước đó sẽ khác số trong app.
- Khôi phục trong 30 ngày: rửa xe ở **Đơn hàng → Đã huỷ → Thùng rác**, nhà trọ ở **Tất cả nhà trọ → Thùng rác**.
- App báo phiếu thu trả chung nhiều hoá đơn thì huỷ phiếu đó trước, rồi xoá.

- **Nhà trọ:** lấy lại được trong **30 ngày**, đủ số liệu như trước lúc xoá. Sau đó app tự xoá hẳn, không lấy lại được nữa. Muốn xoá hẳn ngay thì bấm **Xoá hẳn** và gõ lại mã.
- **Phòng đã từng cho thuê:** lấy lại lúc nào cũng được. Số phòng đang có phòng khác dùng thì đổi số phòng kia trước.
- **Hàng hoá, và phòng chưa từng cho thuê:** không lấy lại được.

## Nhật ký

Chỉ bạn xem được ai đã làm gì:

- Rửa xe: **Cài đặt → Nhật ký**.
- Nhà trọ: **Tất cả nhà trọ**, mục Nhật ký.

## Tải bản sao lưu

Làm **mỗi tuần**, và sau mỗi lần cập nhật app. Nên dùng máy tính.

1. Mở **Sao lưu dữ liệu**, chọn **Cả hai**.
2. Nhập mật khẩu đăng nhập, rồi đặt mật khẩu cho file, từ 12 ký tự.
3. Bấm **Tải bản sao lưu**, chờ xong mới đóng trang.

Cất file và mật khẩu file ở hai nơi khác nhau. **Quên mật khẩu file thì không ai mở được.** File có thông tin khách và ảnh CCCD; xoá các file cũ không cần nữa.

## Nạp bản sao lưu

Chỉ dùng khi có sự cố và đã thống nhất với người quản trị máy chủ. Xem [Nạp file đã tải từ app](../guides/backup-and-restore.md#7-nạp-file-đã-tải-từ-app).
