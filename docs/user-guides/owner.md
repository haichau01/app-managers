# Hướng dẫn chủ tiệm

Đọc [Bắt đầu sử dụng](getting-started.md) và [Hướng dẫn thu ngân](cashier.md) trước. Trang này chỉ ghi những việc chủ tiệm có thêm.

Trên điện thoại, các mục dưới đây nằm ở thanh dưới hoặc trong **Thêm**. Trên máy tính, chúng nằm ở menu trên, nút **Thêm ▾**, và nút tên bạn ở góc phải (có **Cài đặt**).

## Thiết lập lần đầu

Làm lần lượt:

1. **Cài đặt → Thông tin tiệm:** tên, địa chỉ, số điện thoại.
2. **Cài đặt → Tài khoản và quỹ:** thêm tài khoản ngân hàng nhận tiền, chọn tài khoản mặc định.
3. **Cài đặt → Hình thức thanh toán:** thêm hình thức khác nếu cần, ví dụ quẹt thẻ.
4. **Danh mục** và **Hàng hoá:** kiểm tra giá mẫu, sửa cho đúng, thêm món còn thiếu.
5. **Cài đặt → Người dùng:** tạo tài khoản cho thu ngân.
6. Nhập **số dư ban đầu** và ngày bắt đầu cho từng quỹ ở **Tài khoản và quỹ**: số tiền thật đang có trong két và tài khoản. Còn bán thử thì nhập số thử trước; người quản trị xoá dữ liệu thử xong mới nhập số thật.

## Hàng hoá và giá

- **Hàng hoá → Thêm mới hàng hoá:** nhập tên, danh mục, giá bán.
- Bật **Cho phép số lượng lẻ** cho hàng bán theo lít.
- Bật **Nhập giá khi bán** cho việc mỗi lần một giá.
- Không bán nữa thì chọn **Ngừng bán**. Chỉ xoá được hàng chưa bán và chưa nhập kho lần nào; hàng đã có lịch sử thì nhờ quản trị xoá. Khách hàng, danh mục, tài khoản, hình thức thanh toán, loại chi cũng vậy.
- Xoá nhầm thì mở **Thêm → Thùng rác**, bấm **Khôi phục** trong 30 ngày.
- Giá mới áp dụng cho món thêm vào đơn từ lúc đó. Báo cáo cũ không đổi.

## Huỷ hoặc sửa hoá đơn

Mở hoá đơn trong **Đơn hàng**:

- **Huỷ đơn:** nhập lý do. App trừ doanh thu ngày bán và ghi phiếu hoàn tiền.
- **Huỷ và tạo lại:** dùng khi nhập sai. App huỷ hoá đơn cũ và mở đơn mới giống hệt để sửa rồi thu tiền lại. Doanh thu tính vào ngày thu lại.

Hoàn tiền bằng cách khác lúc thu (khách chuyển khoản, bạn trả tiền mặt) thì tạo thêm phiếu **Chuyển quỹ** từ tiền mặt sang tài khoản với cùng số tiền.

## Khách nợ

Mở **Khách hàng**, chọn khách:

- **Cho phép nợ** để thu ngân ghi nợ được cho khách này. Khách phải có số điện thoại hoặc biển số.
- Phiếu thu nợ sai thì mở phiếu và chọn **Huỷ phiếu**, kèm lý do.

Doanh thu tính đủ ở ngày bán. Khách trả nợ chỉ làm tăng quỹ, không tính thêm doanh thu.

## Sổ quỹ

**Sổ quỹ** có ba tab **Tiền mặt**, **Ngân hàng**, **Tổng quỹ**, mỗi tab có đầu kỳ, tổng thu, tổng chi, cuối kỳ.

- Bán hàng và thu nợ tự tạo phiếu thu.
- Trả tiền điện, lương, đi chợ, mua khăn lau: bấm **Tạo phiếu** → **Chi**, chọn **Loại chi**. Chưa có loại cần dùng thì bấm **+ Thêm loại chi**. Đổi tên hoặc ngừng dùng ở **Cài đặt → Loại chi**.
- Mua hàng để bán như nước hoa, nhớt: dùng **Tồn kho → Nhập hàng** và chọn quỹ đã trả tiền; hàng phải bật **Theo dõi tồn kho** trước. Đừng ghi thêm phiếu chi, nếu không sẽ bị tính hai lần.
- Nộp tiền mặt vào ngân hàng: bấm **Tạo phiếu** → **Chuyển quỹ**.
- Ghi sai thì mở phiếu và chọn **Huỷ phiếu**, rồi tạo phiếu mới và chọn đúng ngày cũ ở ô Thời gian. Phiếu từ hoá đơn thì phải huỷ hoá đơn.

App chỉ biết tiền rửa xe. Két dùng chung với việc khác thì số trong app sẽ không bằng tiền thật.

## Kho

Dùng cho hàng cần đếm như nhớt, nước kính; dịch vụ thì không cần.

1. Mở hàng hoá, **Bật theo dõi tồn kho**, rồi nhập **tồn ban đầu**: số đếm thực tế và giá vốn.
2. Mua thêm: **Tồn kho → Nhập hàng**. Chọn quỹ đã trả tiền thì app ghi luôn phiếu chi.
3. Định kỳ đếm hàng: **Tồn kho → Kiểm kho**, nhập số thực tế. App tự tính chênh lệch.

Hết hàng trên sổ vẫn bán được, app chỉ cảnh báo. Phiếu nhập sai thì huỷ; phiếu kiểm kho sai thì lập phiếu kiểm mới.

## Báo cáo

**Báo cáo** đi từ danh mục → hàng hoá → hoá đơn: bấm vào dòng để xem sâu hơn. Chọn thời gian ở trên. Bật **Hiện lợi nhuận** để xem giá vốn và lợi nhuận gộp (chưa trừ điện, nước, lương).

**Báo cáo → Khoản chi** cho biết mỗi loại đã chi bao nhiêu trong thời gian đang chọn. Bấm một loại để xem từng phiếu. Dòng "Nhập hàng: Nhớt" lấy từ phiếu nhập có chọn quỹ trả tiền. Phiếu chi cũ chưa có loại nằm ở "Chưa phân loại". So với **Tổng chi** ở tab Tổng quỹ thì thiếu đúng phần tiền hoàn cho khách.

Nút **Xuất** cho tải Excel, hoặc in; trên điện thoại, tải xong chọn Zalo để gửi; muốn có file PDF thì chọn "Lưu thành PDF" trong hộp thoại in.

## Đơn chờ xử lý

Đơn bán lúc mất mạng đôi khi bị vướng, ví dụ hai máy cùng thu một đơn. Tổng quan sẽ báo số đơn. Mở đơn, xem lý do, rồi chọn:

- **Ghi thành hoá đơn** nếu tiệm thật sự giữ tiền của đơn này.
- **Bỏ** nếu không giữ tiền hoặc đã trả lại khách, kèm lý do.

Chưa xử lý thì đơn chưa vào doanh thu. Nhân viên nghỉ mà điện thoại của họ còn đơn chờ: đăng nhập tài khoản của bạn trên chính máy đó, bấm **Gửi hộ**, rồi xử lý như trên.

## Nhân viên

Ở **Cài đặt → Người dùng**:

- Tạo tài khoản thu ngân, đặt lại mật khẩu cho thu ngân.
- Nhân viên nghỉ việc hoặc mất điện thoại: **Khoá** ngay, người đó bị đăng xuất khỏi mọi máy.

Tạo thêm chủ tiệm, đặt lại mật khẩu cho chủ tiệm khác, đổi vai trò là việc của cấp cao nhất.

## Mỗi ngày

1. Xem **Tổng quan**: doanh thu, đơn đang chờ, đơn chờ xử lý.
2. Đếm tiền mặt, so với cuối kỳ của quỹ tiền mặt trong **Sổ quỹ**. Lệch thì xem lại từng phiếu trong ngày.
