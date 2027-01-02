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

Các nhà trọ hoàn toàn riêng nhau, không chuyển tiền qua lại. Bạn xem được **Báo cáo tất cả nhà trọ** và xoá được ảnh CCCD của khách cũ. Nên xoá ảnh khi không còn cần.

## Xoá và lấy lại

Mọi thứ nhập được đều có nút **Xoá** ở trang của nó. Xoá xong nằm trong **Thùng rác 30 ngày**, sau đó **mất hẳn**.

Trước khi xoá, app hiện bảng ảnh hưởng: quỹ, doanh thu, nợ, kho thay đổi bao nhiêu. Dòng chữ đỏ là chỗ cần xem kỹ. Mục đã dùng thì phải gõ lại tên hoặc mã.

| Xoá | Điều gì xảy ra |
|---|---|
| Hoá đơn, phiếu | Số liệu trở về như chưa từng ghi |
| Khách hàng | Mất luôn mọi hoá đơn, phiếu thu nợ của khách |
| Phòng | Mất luôn hợp đồng, hoá đơn, phiếu của phòng, kể cả khi đang có người thuê |
| Khách thuê | Mất luôn hợp đồng khách đứng tên, hoá đơn, phiếu, ảnh CCCD |
| Nhà trọ | Mất mọi số liệu của nhà trọ. Người quản lý ghi "Chưa giao nhà trọ", bấm **Giao nhà trọ** để giao nơi khác |
| Hàng hoá, danh mục, tài khoản ngân hàng, hình thức thanh toán, loại chi, phí dịch vụ | Chỉ mất chính nó. Hoá đơn, phiếu cũ giữ nguyên |
| Người dùng | Bị đăng xuất ngay. Đơn cũ vẫn ghi tên người đó |

- Trả lại tiền thật cho khách thì dùng **Huỷ**, không dùng Xoá.
- Báo cáo đã in hoặc xuất trước đó sẽ khác số trong app.
- Chưa xoá được thì app ghi rõ cần làm gì trước, ví dụ kiểm kho về 0.
- Chủ tiệm, quản lý nhà trọ chỉ xoá được mục chưa dùng lần nào.

**Lấy lại:** bấm **Khôi phục** ở Thùng rác.

- Rửa xe, tài khoản của tiệm: **Thêm → Thùng rác**.
- Nhà trọ: **Tất cả nhà trọ → Thùng rác**, hoặc **Cài đặt nhà trọ này → Thùng rác**.

Muốn mất hẳn ngay thì bấm **Xoá hẳn**. Không lấy lại được nữa.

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
