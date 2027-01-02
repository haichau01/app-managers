# Phần 3: Đặc tả màn hình và hướng dẫn giao diện (mục 7–8)

[Mục lục](README.md) · Phần trước: [Yêu cầu và tính toán](02-requirements-and-calculations.md) · Phần sau: [Dữ liệu và báo cáo](04-data-and-reports.md)

---

## 7. Đặc tả từng màn hình

### 7.0 Quy ước chung

**Wireframe** là bản phác bố cục bằng chữ; nó chỉ ra vị trí và nội dung, không phải hình thức cuối cùng. Biển số, tên và số tiền trong wireframe là ví dụ.

Các trạng thái dưới đây áp dụng cho mọi màn hình. Từng màn hình chỉ ghi phần riêng.

| Trạng thái | Cách hiện |
|---|---|
| Đang tải | Khung xám giữ chỗ; quá 10 giây thì hiện nút Thử lại |
| Trống | Một câu giải thích và nút làm việc tiếp theo, nếu có |
| Lỗi nhập liệu | Viền đỏ và câu báo lỗi ngay dưới ô; dữ liệu đã nhập không mất |
| Lỗi máy chủ | "Chưa thực hiện được. Vui lòng thử lại." kèm nút Thử lại |
| Mất mạng | Nút nhỏ nền vàng trên thanh đầu trang, không chiếm thêm hàng nên nội dung không bị đẩy xuống: máy tính ghi "Ngoại tuyến · 3 chờ", đặt trước nút Tạo đơn hàng; điện thoại chỉ có biểu tượng mất mạng và số đơn chờ, ở góc phải đầu trang. Chạm để mở M25. Trình đọc màn hình đọc đủ câu "Đang ngoại tuyến. Đơn sẽ lưu trên máy này. 3 đơn chờ đồng bộ". Trước giai đoạn 4 (chưa bán được khi mất mạng) dải chỉ ghi "Đang ngoại tuyến. Kiểm tra kết nối mạng." Nút không dùng được khi ngoại tuyến (bảng ở mục 4.10) bị mờ; số liệu đang xem được giữ và ghi "Cập nhật lúc 14:05" |
| Không có quyền | "Bạn không có quyền xem mục này" và nút về Tổng quan |
| Đang gửi | Nút đổi thành "Đang lưu..." và không bấm lại được |

Trên điện thoại, "bảng trượt" là khung trượt lên từ cạnh dưới. Trên máy tính, nó thành hộp thoại ở giữa màn hình.

---

### M01: Đăng nhập

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Vào app; chủ tiệm và thu ngân |
| Bố cục | Tên tiệm → Tên đăng nhập → Mật khẩu (nút hiện/ẩn) → Đăng nhập → Quên mật khẩu |
| Dữ liệu | Tên tiệm; chưa đặt thì hiện "Quản lý rửa xe" |
| Nút | **Đăng nhập** → M02. **Quên mật khẩu** → hướng dẫn: thu ngân nhờ chủ tiệm đặt lại; chủ tiệm nhờ admin đặt lại (mục 16.6) |
| Kiểm tra | Hai ô không trống. Sai 5 lần liên tiếp: khoá 15 phút; tên không có thật cũng đếm như vậy để câu báo giống tên có thật. Một máy thử quá 10 lần trong 15 phút với cùng một tên, hoặc quá 60 lần với mọi tên, thì tạm chặn |
| Trạng thái riêng | Sai: "Tên đăng nhập hoặc mật khẩu không đúng". Khoá tạm vì sai 5 lần: "Đã nhập sai 5 lần. Thử lại sau 15 phút hoặc nhờ đặt lại mật khẩu". Bị chủ tiệm khoá: "Tài khoản đã bị khoá, liên hệ chủ tiệm". Máy bị tạm chặn: "Thử quá nhiều lần. Đợi 15 phút rồi thử lại" |
| Máy tính | Khung ở giữa, rộng khoảng 400 px |

### M02: Tổng quan

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Xem nhanh tình hình và vào việc; cả hai vai trò |
| Bố cục | Tên tiệm → Hôm nay / Tuần này / Tháng này → thẻ Doanh thu thuần → Số hoá đơn, Giá trị đơn trung bình → Đơn đang chờ → biểu đồ (P3). Không có nút **Tạo đơn hàng** lớn: điện thoại dùng nút Tạo đơn màu cam ở giữa thanh dưới (F10), máy tính dùng nút trên menu ngang |
| Dữ liệu | Số liệu theo kỳ; tối đa 5 đơn đang chờ lâu nhất: biển số hoặc tên khách, thời gian chờ, số tiền |
| Nút | **Tạo đơn** (thanh dưới hoặc menu ngang) → M03. Thẻ doanh thu → M15 (chủ tiệm), M08 (thu ngân). Đơn đang chờ → M09. **Xem tất cả** → M08 tab Đang chờ |
| Kiểm tra | Không có ô nhập |
| Trạng thái riêng | Chưa có đơn: "Hôm nay chưa có hoá đơn". Thu ngân không thấy Tuần này, Tháng này và biểu đồ |
| Máy tính | Các thẻ nằm ngang; đơn đang chờ ở cột phải. Không có nút **Tạo đơn hàng** lớn vì menu ngang đã có |

### M03: Tạo đơn, chọn hàng hoá/dịch vụ

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Chọn hàng nhanh; cả hai vai trò |
| Bố cục | Thanh tiêu đề → tìm kiếm → tab danh mục cha cuộn ngang → hàng nút danh mục con, chỉ hiện khi danh mục đang chọn có con, mặc định Tất cả → danh sách → thanh giỏ hàng cố định dưới |
| Dữ liệu | Danh mục đang hiện; hàng theo dõi kho ghi "Còn 24,5 lít", hết hàng thì chữ đỏ nhưng vẫn chọn được; hàng hoá đang bán: tên, giá, đơn vị, giảm giá mặc định, số lượng đã chọn |
| Nút | Xem bảng nút bên dưới |
| Kiểm tra | Tìm theo tên hoặc mã, không phân biệt hoa thường và dấu |
| Trạng thái riêng | Danh mục trống: "Chưa có hàng hoá" và nút Thêm mới (chủ tiệm). Tìm không thấy: "Không tìm thấy 'abc'". Mất mạng: vẫn chọn được từ danh sách đã tải |
| Máy tính | Hai cột: hàng hoá dạng lưới bên trái, giỏ hàng M04 luôn hiện bên phải |

**Nút và kết quả:**

| Nút | Kết quả khi bấm |
|---|---|
| **+** | Thêm ngay vào đơn. Hàng hoá nhập giá khi bán: mở M05 |
| **Dòng hàng hoá đã chọn** | Mở M05 |
| **Thanh giỏ hàng** | Mở M04 |
| **⚙** (chủ tiệm) | Mở M10 |
| **Thêm mới hàng hoá** (chủ tiệm) | Mở M11 |
| **✕** | Hỏi Lưu tạm / Bỏ đơn / Ở lại. Đơn trống: thoát ngay |

```text
+--------------------------------------+
| ✕  Tạo đơn hàng                  ⚙   |
| [ Tìm tên hoặc mã...              ]  |
| (Tất cả) [Rửa xe] (Vá vỏ) (Nhớt) >   |
+--------------------------------------+
| [ảnh] Trọn gói 4                     |
|       80.000đ / lần             [+]  |
|--------------------------------------|
| [ảnh] Trọn gói 5 chỗ                 |
|       90.000đ / lần             [+]  |
|--------------------------------------|
| [ảnh] Trọn gói 7          Giảm 10%   |
|       90.000đ  (gốc 100.000đ) SL 1[+]|
|--------------------------------------|
| [ + Thêm mới hàng hoá ]              |
+--------------------------------------+
| 1 hàng hoá   90.000đ   [ Xem đơn > ] |
+--------------------------------------+
```

### M04: Giỏ hàng/chi tiết đơn đang tạo

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Kiểm tra đơn trước khi lưu hoặc thu tiền; cả hai vai trò |
| Bố cục | Mã đơn (nếu đã lưu) → khách và biển số → các dòng hàng → giảm giá cả đơn → tổng → nút cố định dưới |
| Dữ liệu | Mỗi dòng: tên, ghi chú, số lượng, đơn giá, **ô giảm giá luôn hiện**, thành tiền |
| Nút | Xem bảng nút bên dưới |
| Kiểm tra | Biển số tối đa 15 ký tự, tự viết hoa. Tên tối đa 100. Số điện thoại 9–11 chữ số. Giảm cả đơn không vượt tổng thành tiền. Cần ít nhất 1 dòng để lưu hoặc thanh toán |
| Trạng thái riêng | Trống: "Chưa chọn hàng hoá/dịch vụ". Đơn vừa bị người khác sửa: "Đơn đã thay đổi trên máy khác" và nút Tải lại. Hàng hoá vừa ngừng bán: dòng đã thêm vẫn bán được. Ngoại tuyến: Lưu tạm mờ, Thanh toán vẫn dùng được. Đơn lưu tạm đã tải về: cảnh báo "Chỉ một máy thu tiền đơn này" |
| Máy tính | Là cột phải của M03 |

**Nút và kết quả:**

| Nút | Kết quả khi bấm |
|---|---|
| **Dòng hàng** hoặc **ô giảm giá** | Mở M05 |
| **−/+** | Đổi số lượng |
| **Thêm hàng** | Về M03 |
| **Giảm giá cả đơn** | Bảng trượt VNĐ/% |
| **Lưu tạm** | Lưu và về M08 tab Đang chờ |
| **Thanh toán** | Mở M06 |
| **⋯** | Huỷ đơn |

```text
+--------------------------------------+
| <  Đơn DH000012                  ⋯   |
| Khách lẻ · 51A-000.00        [Sửa]   |
+--------------------------------------+
| Trọn gói 7                           |
| 100.000đ   Giảm: [10%]               |
| [−]  1  [+]                  90.000đ |
|--------------------------------------|
| Nhớt (lít)                           |
| 280.000đ   Giảm: [10.000đ]           |
| [−] 5,5 [+]               1.485.000đ |
|--------------------------------------|
| [ + Thêm hàng ]                      |
+--------------------------------------+
| Tổng thành tiền           1.575.000đ |
| Giảm giá cả đơn  [Sửa]      75.000đ  |
| KHÁCH PHẢI TRẢ            1.500.000đ |
+--------------------------------------+
| [ Lưu tạm ]        [   Thanh toán  ] |
+--------------------------------------+
```

### M05: Sửa dòng hàng

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Sửa số lượng, giảm giá, ghi chú của một dòng trong đơn này; cả hai vai trò |
| Bố cục | Tên → số lượng → đơn giá → giảm giá (VNĐ/%) → giá mới → ghi chú → thành tiền → nút |
| Dữ liệu | Giá trị hiện tại của dòng; thành tiền đổi ngay khi nhập |
| Nút | **Lưu** → quay về màn trước. **Xoá dòng** → xoá, cho Hoàn tác trong 5 giây. **✕** → bỏ thay đổi |
| Kiểm tra | Số lượng theo mục 5.3. Giảm giá từ 0 đến đơn giá, hoặc 0–100%. Giá mới từ 0 đến đơn giá. Ghi chú tối đa 200 ký tự. Hàng hoá thường: đơn giá chỉ xem. Hàng hoá nhập giá khi bán: đơn giá bắt buộc, lớn hơn 0; ghi chú đổi tên thành **Nội dung công việc**, nên nhập, không bắt buộc |
| Trạng thái riêng | Giá mới cao hơn giá gốc: "Giá mới không được cao hơn đơn giá. Cần thu thêm, hãy chọn Công việc phát sinh". Không cần mạng để sửa |
| Máy tính | Hộp thoại rộng khoảng 480 px; Enter để lưu |

```text
+--------------------------------------+
| Nhớt (lít)                       ✕   |
+--------------------------------------+
| Số lượng (lít)                       |
|   [ − ]      [   5,5   ]      [ + ]  |
|                                      |
| Đơn giá                    280.000đ  |
| Giảm giá   (VNĐ) [%]     [  10.000 ] |
| Giá mới                  [ 270.000 ] |
| Ghi chú    [                       ] |
+--------------------------------------+
| Thành tiền                1.485.000đ |
| [ Xoá dòng ]       [      Lưu      ] |
+--------------------------------------+

Hàng hoá nhập giá khi bán:
+--------------------------------------+
| Công việc phát sinh              ✕   |
| Số lượng    [ − ]    [ 1 ]    [ + ]  |
| Đơn giá *                [  50.000 ] |
| Nội dung công việc                   |
| [ Thay bóng đèn                    ] |
| Giảm giá   (VNĐ) [%]     [       0 ] |
| Giá mới                  [  50.000 ] |
| Thành tiền                  50.000đ  |
| [ Xoá dòng ]       [      Lưu      ] |
+--------------------------------------+
```

### M06: Thanh toán

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Nhập các khoản khách trả; cả hai vai trò |
| Bố cục | Số phải trả → hình thức → các khoản đã nhập → còn thiếu hoặc tiền thối → nút Hoàn tất |
| Dữ liệu | Hình thức đang dùng; tài khoản nhận tiền; mở màn là điền sẵn tiền mặt bằng số phải trả |
| Nút | Xem bảng nút bên dưới |
| Kiểm tra | Theo quy tắc 13–15. Mỗi khoản lớn hơn 0. Chuyển khoản phải có tài khoản. Chỉ một khoản tiền mặt mỗi đơn. Thiếu tiền và chưa bật Ghi nợ thì Hoàn tất mờ. Ghi nợ: bắt buộc chọn khách; thu ngân chỉ chọn được khách "Cho phép nợ". Nợ toàn bộ: xoá số tiền về 0 rồi bật Ghi nợ; khoản 0đ không được lưu. Đã trả đủ mà vẫn bật Ghi nợ: máy chủ từ chối, báo "Khách đã trả đủ, hãy tắt Ghi nợ" |
| Trạng thái riêng | Đơn 0đ: ẩn phần nhập, nút "Hoàn tất đơn 0đ". Chưa có tài khoản: "Chưa có tài khoản nhận tiền" (chủ tiệm có nút Thêm). Mất kết nối khi đang gửi: "Đang kiểm tra kết quả, đừng thu tiền lần nữa" rồi tự hỏi lại máy chủ bằng mã lần thanh toán; sau 15 giây vẫn mất kết nối thì lưu chờ đồng bộ với cùng mã. Riêng đơn có ghi nợ: "Chưa rõ kết quả, đơn đang chờ xác nhận. Đừng thu tiền lần nữa", chuyển vào M25 theo mục 4.3, không mở M07. Ngoại tuyến: ẩn Ghi nợ, phải thu đủ. Máy khác đã thu: "Đơn đã được thu tiền trên máy khác lúc 13:46. Đừng thu thêm tiền" và nút **Xem hoá đơn**, không mở M07 |
| Máy tính | Hộp thoại hai cột: tóm tắt đơn và khoản thanh toán |

**Nút và kết quả:**

| Nút | Kết quả khi bấm |
|---|---|
| **Tiền mặt / Chuyển khoản / khác**, đang có 1 khoản | **Thay** hình thức của khoản đó, điền lại bằng số phải trả. Khách chuyển khoản toàn bộ chỉ cần chạm Chuyển khoản |
| **Tiền mặt / Chuyển khoản / khác**, đang có từ 2 khoản | Đổi hình thức của khoản đang chọn (có viền xanh), giữ số tiền. Tiền mặt bị mờ nếu khoản khác đã là tiền mặt |
| **Nút tiền nhanh** (đúng số, 100.000đ, 200.000đ, 500.000đ) | Điền ô tiền khách đưa. "Đúng số" là phần còn lại sau các khoản khác |
| **+ Thêm khoản** | Thêm khoản mới, điền sẵn số còn thiếu: chuyển khoản nếu đã có tiền mặt, ngược lại là tiền mặt. Còn thiếu 0đ thì nút mờ, ghi "Giảm số tiền ở khoản trên để thêm khoản" |
| **✕** ở một khoản | Xoá khoản; ẩn khi chỉ còn 1 khoản |
| **Hoàn tất** | Gửi máy chủ; xong thì mở M07 |
| **Ghi nợ phần còn thiếu** | Chọn khách hoặc thêm khách mới; hiện nợ cũ và nợ sau đơn này. Không còn thiếu thì ẩn |

```text
+--------------------------------------+
| <  Thanh toán                        |
|          KHÁCH PHẢI TRẢ              |
|           1.500.000đ                 |
+--------------------------------------+
| [Tiền mặt]  (Chuyển khoản)  (Khác)   |
|                                      |
| 1. Tiền mặt                      ✕   |
|    Khách đưa             [ 500.000 ] |
|    [Đúng số] [100k] [200k] [500k]    |
| 2. Chuyển khoản                  ✕   |
|    Vào [ Tài khoản A (mặc định)  v ] |
|    Số tiền             [ 1.000.000 ] |
| [ + Thêm khoản ]                     |
| [ ] Ghi nợ phần còn thiếu            |
|     Khách  [ Chọn khách...        v ]|
+--------------------------------------+
| Đã nhập                   1.500.000đ |
| Còn thiếu                         0đ |
| Tiền thối                         0đ |
| [           HOÀN TẤT               ] |
+--------------------------------------+
```

### M07: Thanh toán thành công

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Xác nhận đơn đã hoàn tất, ghi rõ "Còn nợ" nếu có; cả hai vai trò |
| Bố cục | Dấu xác nhận → mã hoá đơn → số tiền → các khoản → **tiền thối chữ lớn** → nút |
| Dữ liệu | Mã HD, thời gian, khách/biển số, khoản thanh toán, tiền thối |
| Nút | **Tạo đơn mới** → M03 với đơn trống. **Xem hoá đơn** → M09. **Về Tổng quan** → M02 |
| Kiểm tra | Không có ô nhập; nút Quay lại của máy không mở lại đơn cũ |
| Trạng thái riêng | Chỉ hiện sau khi máy chủ xác nhận đã lưu. Riêng đơn ngoại tuyến: ghi rõ "Đã lưu trên máy, chờ đồng bộ" và mã tạm thay mã HD. Số liệu lấy từ hoá đơn máy chủ trả về |
| Máy tính | Hộp thoại giữa màn hình |

### M08: Danh sách đơn hàng

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Xem đơn và tổng doanh thu theo ngày; chủ tiệm mọi ngày, thu ngân chỉ hôm nay |
| Bố cục | Tiêu đề, tìm kiếm → thời gian, lọc → tab Hoá đơn / Đang chờ / Đã huỷ → tổng và số đơn → danh sách theo ngày |
| Dữ liệu | Mã, giờ, khách, biển số, số tiền, hình thức. Trả kết hợp ghi "Tiền mặt + Chuyển khoản" |
| Nút | **Thời gian** → M18. **Lọc** → hình thức thanh toán. **Dòng** → M09; đơn đang chờ → M04. **Tạo đơn** → M03 |
| Kiểm tra | Tìm theo mã, biển số, tên, số điện thoại **trong khoảng thời gian đang chọn** |
| Trạng thái riêng | Không có: "Không có hoá đơn trong thời gian này". Đang tìm hoặc lọc: tổng ghi "Tổng theo bộ lọc"; lọc hình thức thì hiện thêm tổng phần tiền của hình thức đó. Thu ngân: thời gian cố định "Hôm nay" |
| Máy tính | Bảng có cột; bộ lọc bên trái; mỗi trang vừa một màn (8.4). Điện thoại cuộn để tải thêm |

Cách lấy thời gian của từng tab:

| Tab | Lọc theo | Tổng ở trên |
|---|---|---|
| Hoá đơn (mặc định) | Lúc hoàn tất. Dòng còn nợ ghi "Còn nợ 1.000.000đ" chữ đỏ; bộ lọc có thêm "Còn nợ" | Doanh thu thuần, số hoá đơn; có nợ thì thêm "Trong đó còn nợ" |
| Đang chờ | Không lọc; chờ lâu nhất trước | Tổng tạm tính, ghi "chưa tính doanh thu" |
| Đã huỷ | Lúc huỷ; hiện kèm ngày bán và lý do. Thu ngân: chỉ hoá đơn bán và huỷ trong hôm nay, và đơn lưu tạm huỷ hôm nay | Số đơn đã huỷ |

```text
+--------------------------------------+
| Đơn hàng                        🔍   |
| [ 01/12/2026 v ]           [ Lọc ]   |
| [Hoá đơn]    Đang chờ (2)   Đã huỷ   |
+--------------------------------------+
| Doanh thu                 1.500.000đ |
| 1 hoá đơn                            |
+--------------------------------------+
| HÔM NAY, 01/12/2026                  |
| HD000001                  1.500.000đ |
| 13:46 · Khách lẻ · 51A-000.00        |
| Tiền mặt + Chuyển khoản              |
|--------------------------------------|
+--------------------------------------+
| Tổng quan  Đơn  (+)  Sổ quỹ   Thêm   |
+--------------------------------------+
```

### M09: Chi tiết đơn và huỷ đơn

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Tra cứu và huỷ đơn; thu ngân chỉ xem hoá đơn bán hôm nay và đơn lưu tạm huỷ hôm nay |
| Bố cục | Mã, trạng thái → khách → dòng hàng → tổng và giảm giá → khoản thanh toán → phiếu quỹ liên quan (chủ tiệm) → lịch sử → nút Huỷ |
| Dữ liệu | Toàn bộ số liệu như ví dụ 6.2; mã DH và HD; người tạo, người thu tiền, người huỷ, lý do |
| Nút | **Huỷ đơn** → bảng trượt: lý do, số tiền hoàn theo từng quỹ, **Xác nhận huỷ**. **Huỷ và tạo lại** (chủ tiệm, chỉ với hoá đơn) → cùng bảng trượt, xong mở đơn lưu tạm mới ở M04, theo mục 4.4. **Thu nợ** (khi còn nợ) → M22. **Phiếu quỹ** → chi tiết phiếu ở M14. **Xoá hoá đơn** (cấp cao nhất, Quản trị; cuối trang ở mọi máy) → bảng ảnh hưởng, gõ lại mã (F54). Đơn lưu tạm: **Xoá đơn** |
| Kiểm tra | Hoá đơn: chỉ chủ tiệm, lý do 3–200 ký tự. Đơn lưu tạm: lý do không bắt buộc |
| Trạng thái riêng | Quỹ sẽ âm sau khi hoàn: cảnh báo, vẫn cho xác nhận. Người khác vừa huỷ: "Đơn đã được huỷ trước đó", không tạo phiếu chi lần hai. Đã huỷ: dải đỏ trên cùng, không còn nút, trừ Xoá hoá đơn |
| Máy tính | Hai cột: hàng hoá bên trái, tiền và lịch sử bên phải |

### M10: Quản lý danh mục

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Thêm, đổi tên, sắp xếp, ẩn, xoá danh mục; chủ tiệm |
| Bố cục | Tiêu đề → danh sách danh mục → nút **Thêm danh mục** cố định dưới |
| Dữ liệu | Tên, số hàng hoá đang bán, trạng thái ẩn |
| Nút | **Thêm danh mục** → nhập tên, chọn danh mục cha nếu là danh mục con. **Dòng** → M11 lọc danh mục đó. **⋯** → Đổi tên / Chuyển danh mục cha / Ẩn hoặc Hiện / Xoá / Lên trên / Xuống dưới. Sắp xếp bằng Lên trên, Xuống dưới trong nhóm cùng cha, không kéo thả |
| Kiểm tra | Tên 1–50 ký tự, không trùng danh mục cùng cha (không phân biệt hoa thường). Danh mục đang có con thì không đặt làm con của danh mục khác, phải chuyển hoặc xoá con trước khi xoá cha. Ẩn cha thì các con không hiện ở M03; mỗi con giữ trạng thái ẩn riêng, hiện lại cha thì con trở về như trước |
| Trạng thái riêng | Xoá khi còn hàng hoá: "Danh mục còn 5 hàng hoá. Hãy chuyển hàng hoá hoặc ẩn danh mục". Đã từng bán: chỉ cấp cao nhất và Quản trị xoá được (mục 4.12). Mở từ M03: có nút **Quay lại đơn** |
| Máy tính | Bảng; danh mục bên trái, hàng hoá M11 bên phải |

### M11: Danh sách hàng hoá và form thêm/sửa

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Quản lý hàng hoá/dịch vụ và giá; chủ tiệm |
| Bố cục danh sách | Tìm kiếm → tab danh mục → lọc Đang bán/Ngừng bán → danh sách → **Thêm mới hàng hoá** |
| Bố cục form | Tên* → Danh mục* → Giá bán* → Giảm giá (VNĐ/%) → Giá sau giảm → Đơn vị → Cho phép số lượng lẻ → Nhập giá khi bán → Theo dõi tồn kho → Giá vốn → Ảnh → Trạng thái → **Lưu** cố định dưới |
| Dữ liệu | Mã, tên, giá, giảm giá, đơn vị, trạng thái |
| Nút | **Lưu** → về danh sách, hoặc về đúng đơn nếu mở từ M03. **Lưu và thêm tiếp** → form trống, giữ danh mục. **Ngừng bán/Bán lại**. **Xoá**: chủ tiệm chỉ xoá được hàng chưa có lịch sử (mục 4.12) |
| Kiểm tra | Theo bảng ở mục 5.2. Giá vốn từ 0; hàng theo dõi kho thì chỉ xem, tự tính. Bật theo dõi: mở M24 nhập tồn ban đầu. Chỉ tắt được khi tồn bằng 0. Công tắc Theo dõi tồn kho chỉ hiện từ giai đoạn 3 |
| Trạng thái riêng | Trùng tên: cảnh báo vàng, vẫn lưu được. Thoát khi chưa lưu: hỏi lại. Đổi giá: ghi chú "Chỉ áp dụng khi thêm vào đơn từ bây giờ" |
| Máy tính | Danh sách dạng bảng; form là khung bên phải |

### M12: Sổ quỹ 3 tab

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Biết tiền vào, ra và còn lại của mảng rửa xe; chủ tiệm |
| Bố cục | Tiêu đề, Xuất → thời gian → tab Tiền mặt / Ngân hàng / Tổng quỹ → đầu kỳ, tổng thu, tổng chi, cuối kỳ → Xem chi tiết → giao dịch theo ngày → nút + |
| Dữ liệu | Giao dịch: nội dung, giờ, người tạo, mã phiếu, quỹ, số tiền (+ xanh lá, − đỏ) |
| Nút | **Thời gian** → M18. **Xem chi tiết** → M13. **Giao dịch** → hoá đơn (M09) hoặc chi tiết phiếu. **+** → M14. **Xuất** → M19 |
| Kiểm tra | Không có ô nhập; lọc theo loại giao dịch và tài khoản |
| Trạng thái riêng | Cuối kỳ âm: chữ đỏ và "Quỹ đang âm, hãy kiểm tra phiếu". Kỳ có số dư ban đầu: ghi chú dưới đầu kỳ. Chuyển quỹ ở Tổng quỹ: hiện màu xám, ghi "không tính thu/chi". Lọc giao dịch không làm đổi 4 số tổng |
| Máy tính | Tab quỹ bên trái, thời gian bên phải trên một hàng; 4 số nằm ngang, Cuối kỳ có nền xanh nhạt; dòng "Giao dịch" có ô lọc bên phải; giao dịch dạng bảng, trống thì câu báo nằm trong khung |

```text
+--------------------------------------+
| Sổ quỹ                      [ Xuất ] |
| [ 01/12/2026 v ]           [ Lọc ]   |
| [Tiền mặt]   Ngân hàng    Tổng quỹ   |
+--------------------------------------+
| Đầu kỳ                    2.000.000đ |
| Tổng thu                    500.000đ |
| Tổng chi                    700.000đ |
| CUỐI KỲ                   1.800.000đ |
|            Xem chi tiết >            |
+--------------------------------------+
| HÔM NAY, 01/12/2026                  |
| Chuyển sang Tài khoản A    −400.000đ |
| 17:30 · Chủ tiệm · CQ000001          |
|--------------------------------------|
| Chi tiền điện              −300.000đ |
| 15:10 · Chủ tiệm · PC000001          |
|--------------------------------------|
| Thu bán hàng HD000001      +500.000đ |
| 13:46 · Thu ngân · PT000001     ( + )|
+--------------------------------------+
```

### M13: Chi tiết quỹ và tài khoản

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Xem số dư từng quỹ; chủ tiệm |
| Bố cục | Thời gian → Tổng quỹ → Tiền mặt → Ngân hàng → từng tài khoản → **Thêm tài khoản** |
| Dữ liệu | Mỗi mục: đầu kỳ, thu, chi, cuối kỳ; nhãn "Mặc định", "Ngừng dùng"; chỉ hiện 3 số cuối của số tài khoản |
| Nút | **Một quỹ** → danh sách giao dịch riêng của quỹ đó. **Thêm/Sửa tài khoản** → form. **Đặt mặc định**. **Ngừng dùng**. **Xuất** → M19 |
| Kiểm tra | Tên gợi nhớ bắt buộc, không trùng. Tên ngân hàng, số tài khoản không bắt buộc. Số dư ban đầu là số nguyên, cho phép âm, tối đa ±999.999.999.999đ. Ngày bắt đầu không ở tương lai và không sau giao dịch đầu tiên |
| Trạng thái riêng | Tài khoản đã có giao dịch: chủ tiệm chỉ ngừng dùng; cấp cao nhất và Quản trị xoá được khi số dư bằng 0 (mục 4.12). Không ngừng dùng được tài khoản mặc định khi chưa chọn tài khoản khác. Sửa số dư ban đầu: cảnh báo mọi số dư sau đó sẽ đổi; ghi nhật ký |
| Máy tính | Bảng các quỹ; bấm một dòng mở giao dịch bên phải |

### M14: Tạo phiếu thu/chi/chuyển quỹ

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Ghi tiền vào, ra ngoài đơn hàng; chủ tiệm |
| Bố cục | Loại: Thu / Chi / Chuyển quỹ → số tiền → quỹ (chuyển quỹ: từ quỹ, đến quỹ) → loại chi (chỉ khi chi) → lý do (khi chi ghi "Ghi chú") → thời gian → **Lưu phiếu** |
| Dữ liệu | Loại chi: các loại đang dùng ở M20 (F52). Dưới ô có câu nhắc: mua hàng để bán thì dùng Nhập hàng (M24), để khỏi tính hai lần |
| Nút | **Lưu phiếu** → M12. **+ Thêm loại chi** → bảng trượt nhập tên, lưu xong chọn luôn loại đó. Ở chi tiết phiếu: **Huỷ phiếu** kèm lý do |
| Kiểm tra | Số tiền là số nguyên lớn hơn 0, tối đa 999.999.999.999đ. Chi: loại chi bắt buộc; ghi chú tối đa 200 ký tự, để trống thì nội dung phiếu là tên loại chi. Thu: lý do 1–200 ký tự. Chuyển quỹ: lý do không bắt buộc. Hai quỹ phải khác nhau. Chỉ chọn quỹ đang dùng; phiếu đã ghi ở quỹ ngừng dùng vẫn huỷ được. Thời gian không ở tương lai, không trước ngày bắt đầu của quỹ. Mỗi lần mở form có một mã chống trùng, nên bấm hoặc gửi lại nhiều lần chỉ ghi một phiếu |
| Trạng thái riêng | Chi làm quỹ âm: cảnh báo, vẫn cho lưu. Ghi lùi ngày: "Số dư từ ngày này trở đi sẽ thay đổi". Phiếu tự tạo từ đơn: không có nút Huỷ phiếu, ghi "Muốn huỷ, hãy huỷ hoá đơn". Mất kết nối khi gửi: tự hỏi lại bằng mã chống trùng như M22 |
| Máy tính | Hộp thoại |

### M15: Báo cáo theo danh mục (cấp 1)

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Xem doanh thu từng danh mục; chủ tiệm |
| Bố cục | Chuyển Theo danh mục / Theo hàng hoá / Khoản chi (M27); điện thoại ghi Danh mục / Hàng hoá / Khoản chi → thời gian → **thẻ tổng** (doanh thu thuần, số danh mục có bán) → bảng |
| Dữ liệu | Danh mục, SL bán, Doanh thu thuần, **Tỷ trọng** (thanh ngang và % doanh thu thuần của dòng so với tổng). Chỉ hiện danh mục có bán trong kỳ. Danh mục có con: mũi tên ▸ mở các con thụt vào, nối với cha bằng đường chữ L, và dòng "Trực tiếp" nếu có bán ở cha. Thẻ tổng chỉ cộng danh mục cha. Công tắc **Hiện lợi nhuận** (mặc định tắt) thêm cột Giá vốn và Lợi nhuận gộp, dùng chung cho M15–M17 và file xuất |
| Nút | **Danh mục** → M16 lọc danh mục đó; danh mục cha gồm cả các con. **Tiêu đề cột** → sắp xếp. **Xuất/In** → M19 |
| Kiểm tra | Chỉ có bộ lọc thời gian |
| Trạng thái riêng | Không có: "Không có doanh thu trong thời gian này" |
| Máy tính | Bộ lọc bên trái, bảng bên phải. Thời gian là một nút, ngày cụ thể ghi bên dưới; hai ô Từ, Đến chỉ hiện khi chọn Tuỳ chỉnh. Cả dòng bấm được, có dấu › ở cuối. Điện thoại: chọn thời gian và **Hiện lợi nhuận** chung một hàng; mỗi danh mục là một dòng gồm tên, SL, doanh thu, thanh tỷ trọng; nút sắp xếp thay tiêu đề cột |

```text
Máy tính:
+------------------+------------------------------------------------------+
| BÁO CÁO          | Báo cáo                                [Xuất] [In]    |
| (•) Theo danh mục | Theo danh mục                                        |
| ( ) Theo hàng hoá+------------------------------------------------------+
|                  | Doanh thu thuần · Hôm nay   | Danh mục có bán         |
| THỜI GIAN        | 1.500.000đ                  | 2                       |
| [ Hôm nay     v] +-------------+-------+-----------+-----------------+--+
| 01/12/2026       | Danh mục    | SL bán| DT thuần v| Tỷ trọng        |  |
|                  | Nhớt        |   5,5 | 1.414.286 | ██████████  94% | >|
| Hiện lợi nhuận ○ | v Rửa xe    |     1 |    85.714 | ▌            6% | >|
|                  |  └ Ô tô     |     1 |    85.714 | ▌            6% | >|
+------------------+-------------+-------+-----------+-----------------+--+
```

### M16: Báo cáo theo hàng hoá (cấp 2)

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Xem doanh thu từng hàng hoá/dịch vụ; chủ tiệm |
| Bố cục | Như M15, thêm bộ lọc danh mục và ô tìm kiếm |
| Dữ liệu | Mã hàng, Tên hàng, SL bán, Doanh thu thuần |
| Nút | **Hàng hoá** → M17. **Đường dẫn** → về cấp 1. **Tiêu đề cột** → sắp xếp. **Xuất/In** → M19 |
| Kiểm tra | Tìm theo mã hoặc tên; khi tìm, thẻ tổng ghi "Tổng theo bộ lọc" |
| Trạng thái riêng | Mở trực tiếp: danh mục là "Tất cả". Hàng hoá từng bán ở hai danh mục: mở theo "Tất cả" chỉ có một dòng gộp |
| Máy tính | Như M15. Điện thoại: mã hàng nằm dưới tên hàng |

```text
+------------------+-----------------------------------------------+
| BÁO CÁO          | Báo cáo > Nhớt                  [Xuất] [In]   |
| ( ) Theo danh mục | Từ 01/12/2026 đến 01/12/2026                  |
| (•) Theo hàng hoá+----------+---------------+--------+-----------+
| THỜI GIAN        | Mã hàng  | Tên hàng      | SL bán | DT thuần v|
| [ Hôm nay     v] +----------+---------------+--------+-----------+
| DANH MỤC          | Tổng: 1  |               |    5,5 | 1.414.286đ|
| [ Nhớt        v] +----------+---------------+--------+-----------+
| [ Tìm...       ] | SP000014 | Nhớt (lít)  > |    5,5 | 1.414.286đ|
+------------------+----------+---------------+--------+-----------+
```

### M17: Các hoá đơn chứa một hàng hoá (cấp 3)

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Biết doanh thu của một hàng hoá đến từ hoá đơn nào; chủ tiệm |
| Bố cục | Đường dẫn → tên hàng → thời gian → thẻ tổng: doanh thu thuần (kèm số hoá đơn, SL), niêm yết, chênh lệch → bảng |
| Dữ liệu | Mã hoá đơn, Thời gian, SL, Giá trị niêm yết, Doanh thu thuần, Chênh lệch. **Chỉ phần của hàng hoá đang xem.** Một hoá đơn có nhiều dòng của cùng hàng hoá thì cộng thành một dòng |
| Nút | **Hoá đơn** → M09. **Đường dẫn** → cấp trên. Máy tính: chữ liên kết xanh phía trên tiêu đề, không lặp cấp đang xem vì tiêu đề đã ghi; mỗi liên kết cao 44px. Điện thoại: không có hàng đường dẫn; dòng nhỏ dưới tiêu đề ghi "Báo cáo › Nhớt · SP000014", nút ‹ về cấp trên. **Tiêu đề cột** → sắp xếp. **Xuất/In** → M19 |
| Kiểm tra | Chỉ có bộ lọc thời gian |
| Trạng thái riêng | Mặc định mới nhất trước. Hoá đơn đã huỷ không hiện |
| Máy tính | Bảng 6 cột, mỗi trang vừa một màn (8.4); thẻ tổng là của mọi trang. Chênh lệch bằng 0 ghi "—". Điện thoại: mỗi hoá đơn là một dòng trong cùng một khung; không lệch giá thì ghi "Đúng giá niêm yết" |

```text
+------------------+--------------------------------------------------------------+
| THỜI GIAN        | Báo cáo › Nhớt                       (chữ liên kết)          |
| [ Hôm nay     v] | Nhớt (lít)                                     [Xuất] [In]   |
| 01/12/2026       | SP000014 · đơn vị lít                                        |
|                  | +----------------------+ +--------------+ +---------------+  |
|                  | | Doanh thu thuần      | | Niêm yết     | | Chênh lệch    |  |
|                  | | 1.414.286đ           | | 1.540.000đ   | | 125.714đ      |  |
|                  | | 1 hoá đơn · SL 5,5   | |              | |               |  |
|                  | +----------------------+ +--------------+ +---------------+  |
|                  +----------+-------------+-----+----------+----------+---------+
|                  | Mã HĐ    | Thời gian v | SL  | Niêm yết | DT thuần | C. lệch |
|                  | HD000001 | 01/12 13:46 | 5,5 | 1.540.000| 1.414.286| 125.714 |
+------------------+----------+-------------+-----+----------+----------+---------+

Điện thoại:
+--------------------------------------+
| <  Nhớt (lít)                [Xuất]  |
|    Báo cáo › Nhớt · SP000014         |
| [ 01/12/2026                     v ] |
| Doanh thu thuần · 1 hoá đơn · SL 5,5 |
| 1.414.286đ                           |
| [Niêm yết 1.540.000đ][Lệch 125.714đ] |
|--------------------------------------|
| HD000001                 1.414.286đ >|
| 01/12 13:46 · SL 5,5                 |
| Niêm yết 1.540.000đ · Lệch 125.714đ  |
+--------------------------------------+
```

### M18: Bộ chọn thời gian

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Chọn kỳ xem, dùng chung; chủ tiệm (thu ngân luôn là Hôm nay) |
| Bố cục | Hôm nay → Hôm qua → Tuần này → 7 ngày qua → Tháng này → Tháng trước → Toàn thời gian → Tuỳ chỉnh → Đóng |
| Dữ liệu | Dấu chọn ở mục đang dùng; hiện ngày cụ thể bên cạnh. Nút mở bảng chỉ ghi ngày, không kèm tên mục; Toàn thời gian thì ghi tên. Ngày luôn nằm một dòng: màn hẹp mà chữ phóng to thì chữ trên nút tự nhỏ lại |
| Nút | **Mục nhanh** → áp dụng ngay. **Tuỳ chỉnh** → lịch; chạm một ngày để xem ngày đó, chạm hai ngày để chọn khoảng; **Áp dụng** |
| Kiểm tra | Từ ngày không sau đến ngày; không chọn ngày tương lai |
| Trạng thái riêng | Không cần mạng để chọn; sau khi chọn thì màn trước tải lại |
| Máy tính | Danh sách thả xuống và lịch hai tháng |

| Mục | Khoảng thời gian |
|---|---|
| Tuần này | Từ thứ Hai đến hôm nay |
| 7 ngày qua | Hôm nay và 6 ngày trước đó |
| Tháng này | Từ ngày 1 đến hôm nay |
| Tháng trước | Trọn tháng trước |
| Toàn thời gian | Từ ngày có dữ liệu đầu tiên đến hôm nay |

### M19: Xuất báo cáo

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Tải file hoặc in; chủ tiệm |
| Bố cục | Tên báo cáo → thời gian và bộ lọc đang dùng → với báo cáo quỹ: Tiền mặt / Tài khoản / Tổng hợp (mặc định chọn cả ba) → **Tải Excel** → **In hoặc lưu PDF** |
| Dữ liệu | Lấy đúng bộ lọc của màn trước, không chọn lại ở đây |
| Nút | **Tải Excel** → lưu file. **In hoặc lưu PDF** → mở bản in khổ A4 của báo cáo; trong hộp thoại in chọn máy in, hoặc chọn "Lưu thành PDF" để có file PDF |
| Kiểm tra | Chọn ít nhất một phần |
| Trạng thái riêng | "Đang tạo file..."; không có dữ liệu vẫn xuất được file có dòng tổng bằng 0; lỗi thì có nút Thử lại |
| Máy tính | Hộp thoại; điện thoại mở bảng chia sẻ của máy sau khi tải |

### M20: Cài đặt

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Thiết lập tiệm; chủ tiệm |
| Bố cục | 6 mục: Thông tin tiệm · Người dùng · Hình thức thanh toán · Tài khoản và quỹ · Loại chi · Nhật ký. Chủ tiệm chỉ thấy 5 mục đầu; Nhật ký chỉ cấp cao nhất thấy |
| Dữ liệu | Tiệm: tên, địa chỉ, số điện thoại. Người dùng: họ tên đầy đủ, vai trò, trạng thái; form có hai ô "Họ và tên đệm" (không bắt buộc) và "Tên". Hình thức: tên, loại, tài khoản mặc định, thứ tự. Loại chi: tên, trạng thái. Nhật ký: thời gian, người, việc, trước/sau |
| Nút | **Thêm/Sửa** → form. **Khoá/Mở khoá** người dùng. **Đặt lại mật khẩu**. **Ngừng dùng** hình thức. **Tài khoản và quỹ** → M13. Sửa người dùng chỉ đổi họ tên và vai trò; tên đăng nhập không đổi sau khi tạo. Đặt lại mật khẩu: chủ tiệm gõ mật khẩu mới hai lần, mọi phiên của người đó kết thúc |
| Kiểm tra | Tên tiệm bắt buộc. Tên đăng nhập 4–30 ký tự, không dấu, không trùng. Tên người dùng bắt buộc, họ và tên đệm không bắt buộc, mỗi ô tối đa 50 ký tự. Mật khẩu từ 8 ký tự. Loại chi: tên 1–50 ký tự, không trùng, không phân biệt hoa thường. Hình thức: tên không trùng; loại Tiền mặt hoặc Chuyển khoản, không đổi loại sau khi đã dùng |
| Phạm vi người dùng | Đây là **trang quản trị rửa xe**; phòng trọ có trang quản trị riêng (PM14, mục 17.7). Chỉ thấy và sửa tài khoản chủ tiệm, thu ngân; nhật ký ở đây chỉ có phần rửa xe và chỉ cấp cao nhất xem. Chủ tiệm chỉ tạo thu ngân; cấp cao nhất tạo cả chủ tiệm. Chủ tiệm chỉ đặt lại mật khẩu cho thu ngân và không đổi được vai trò; hai việc này với chủ tiệm chỉ cấp cao nhất làm. Tiệm chưa có cấp cao nhất thì admin dùng lệnh trên máy chủ |
| Trạng thái riêng | Không khoá được chủ tiệm cuối cùng. Không ngừng dùng được hình thức cuối cùng. Hình thức, loại chi, tài khoản đã dùng: chủ tiệm chỉ ngừng dùng; xoá theo mục 4.12. Xoá người dùng chỉ cấp cao nhất và Quản trị thấy. Nhật ký chỉ xem. Chủ tiệm không tự khoá, tự đổi vai trò hay tự đặt lại mật khẩu của mình ở đây; đổi mật khẩu của mình dùng Đổi mật khẩu. Không hạ được chủ tiệm cuối cùng xuống thu ngân. Nhật ký mới nhất trước, lọc theo khoảng ngày và người |
| Máy tính | Menu cài đặt bên trái có biểu tượng, nội dung bên phải. Danh sách người dùng: vòng tròn chữ cái đầu tên, nhãn chỉ hiện khi "Đã khoá"; Sửa, Đặt lại mật khẩu, Khoá nằm trong nút ⋯, Khoá có hỏi xác nhận; người đang khoá có sẵn nút **Mở khoá**. Điện thoại: các mục chia nhóm Tiệm · Bán hàng · Người dùng · Nhật ký (nhóm cuối chỉ cấp cao nhất thấy), mỗi mục có dòng tóm tắt |

### M21: Khách hàng và công nợ

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Tìm khách, xem nợ; cả hai vai trò |
| Bố cục | Tìm kiếm → lọc Tất cả / Đang nợ → tổng nợ (chủ tiệm) → danh sách → **Thêm khách**. Chi tiết: thông tin → còn nợ → hoá đơn còn nợ → lịch sử thu nợ |
| Dữ liệu | Tên, số điện thoại, biển số, còn nợ, ngày nợ cũ nhất |
| Nút | **Khách** → chi tiết. **Thu nợ** → M22. **Hoá đơn** → M09 (thu ngân chỉ mở được hoá đơn hôm nay). **Sửa** → tên, số điện thoại, biển số (cả hai vai trò). **Cho phép nợ**, **Ngừng dùng**, **Xuất** (chủ tiệm) |
| Kiểm tra | Tên 1–100 ký tự. Số điện thoại 9–11 chữ số; trùng thì cảnh báo. Muốn nợ phải có số điện thoại hoặc biển số; khách đang được phép nợ hoặc còn nợ thì không xoá trống cả hai |
| Trạng thái riêng | Không có khách nợ: "Không có khách nào đang nợ". Khách đã có hoá đơn: chủ tiệm chỉ ngừng dùng khi hết nợ; cấp cao nhất và Quản trị xoá được cùng mọi hoá đơn của khách (mục 4.12). Sửa khách: ghi chú "Đơn cũ giữ thông tin lúc bán" |
| Máy tính | Danh sách bên trái, chi tiết bên phải |

### M22: Thu nợ

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Ghi tiền khách trả nợ; cả hai vai trò |
| Bố cục | Tên khách, còn nợ → số tiền → hình thức, tài khoản → trừ vào: Cũ nhất trước / Một hoá đơn → còn nợ sau khi thu → **Thu nợ** |
| Dữ liệu | Điền sẵn toàn bộ số nợ; mở từ M09 thì điền nợ của hoá đơn đó |
| Nút | **Thu nợ** → lưu, hiện mã phiếu, về màn trước. Ở chi tiết phiếu: **Huỷ phiếu** kèm lý do (chủ tiệm) |
| Kiểm tra | Theo mục 6.5. Chuyển khoản không vượt số nợ; tiền mặt dư thì hiện tiền thối |
| Trạng thái riêng | Nợ vừa đổi trên máy khác: "Số nợ đã thay đổi" và tải lại. Mất kết nối khi gửi: tự hỏi lại bằng mã chống trùng như M06 |
| Máy tính | Hộp thoại |

### M23: Tồn kho

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Xem còn bao nhiêu hàng; chủ tiệm. Thu ngân xem số tồn ở M03 |
| Bố cục | Tìm kiếm → danh mục → lọc Tất cả / Hết hoặc âm → tổng giá trị tồn → danh sách → **Nhập hàng**, **Kiểm kho** |
| Dữ liệu | Mã, tên, tồn, đơn vị, giá vốn, giá trị tồn = làm tròn(tồn × giá vốn) |
| Nút | **Hàng hoá** → lịch sử nhập xuất. **Nhập hàng**, **Kiểm kho** → M24. **Xuất** → M19 |
| Kiểm tra | Không có ô nhập ngoài tìm kiếm và lọc |
| Trạng thái riêng | Chưa có: "Chưa có hàng nào theo dõi tồn kho" và nút mở M11. Tồn âm: chữ đỏ, "Hãy nhập hàng hoặc kiểm kho" |
| Máy tính | Bảng; lịch sử ở khung bên phải |

### M24: Phiếu nhập hàng, kiểm kho, tồn ban đầu

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Ghi thay đổi số lượng hàng ngoài bán hàng; chủ tiệm |
| Bố cục | Loại phiếu → thêm hàng → các dòng → ghi chú → tổng → **Lưu phiếu**. Nhập hàng có thêm nhà cung cấp (chữ tự nhập) và "Trả tiền từ quỹ" |
| Dữ liệu | Nhập: số lượng, giá một đơn vị, thành tiền. Tồn ban đầu: thêm tồn sổ và chênh lệch nếu đã có biến động. Kiểm kho: tồn sổ, thực tế, chênh lệch |
| Nút | **Lưu phiếu** → M23. Ở chi tiết phiếu nhập: **Huỷ phiếu** kèm lý do |
| Kiểm tra | Số lượng theo mục 5.3; kiểm kho cho phép 0. Giá từ 0. Tồn ban đầu: nhập số đếm thực tế, một lần cho mỗi lần bật theo dõi, theo mục 6.6; đã lỡ bán vẫn nhập được. Phiếu chi chỉ tạo khi tổng lớn hơn 0 |
| Trạng thái riêng | Tồn đổi trong lúc kiểm: hiện tồn mới và yêu cầu xác nhận lại. Quỹ âm: cảnh báo, vẫn cho lưu. Phiếu kiểm kho sai: lập phiếu kiểm kho mới, không huỷ |
| Máy tính | Bảng nhập nhiều dòng |

### M25: Chờ đồng bộ và đơn chờ xử lý

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Biết đơn nào chưa lên máy chủ; cả hai vai trò. Tab Chờ xử lý và nút Gửi hộ: chỉ chủ tiệm |
| Bố cục | Tab Trên máy này / Chờ xử lý → số đơn và tổng tiền → danh sách → **Đồng bộ ngay**. Mở từ dải ngoại tuyến hoặc M08; chủ tiệm thấy số đơn chờ xử lý ở M02 |
| Dữ liệu | Mã tạm, giờ bán, khách, số tiền, hình thức, người bán, thiết bị; đơn ghi nợ chưa rõ kết quả ghi "Chờ xác nhận"; đơn vướng có lý do, số thực giữ và số máy chủ tính |
| Nút | **Đồng bộ ngay**. **Gửi hộ** (chủ tiệm, với đơn của người khác trên máy này) → đơn vào Chờ xử lý. **Đơn** → xem nội dung. Đơn vướng: **Ghi thành hoá đơn** hoặc **Bỏ** |
| Kiểm tra | Bỏ đơn: lý do 3–200 ký tự. Ghi đơn lệch tiền: hiện trước hoá đơn, phần thu khác hoặc phần giảm thêm theo quy tắc 8 mục 4.10. Người dùng không xoá được đơn đang chờ đồng bộ |
| Trạng thái riêng | Không có: "Mọi đơn đã đồng bộ". Phiên hết hạn: yêu cầu đăng nhập lại đúng người bán, đơn vẫn giữ. Người bán bị khoá: "Nhờ chủ tiệm đăng nhập trên máy này để gửi hộ". Quá 24 giờ: chữ đỏ |
| Máy tính | Bảng; nội dung đơn ở khung bên phải |

### M26: Sao lưu dữ liệu

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Tải bản sao lưu về máy và nạp lại khi có sự cố (mục 4.11); chỉ cấp cao nhất |
| Phạm vi | Một trang, chọn **Cả hai** (chọn sẵn) · **Rửa xe** · **Nhà trọ**. Tên file ghi rõ phần, ví dụ `ca-hai-2026-12-19`, `rua-xe-2026-12-19`, `nha-tro-2026-12-19` |
| Bố cục | Lần tải gần nhất của từng phần → phần Tải về có 3 lựa chọn → dòng liên kết **Nạp từ file**, mở trang riêng để không bấm nhầm |
| Dữ liệu | Tải về: giờ và người tải gần nhất. Nạp: giờ tạo file, tên tiệm trong file; mỗi phần một thẻ có ô chọn, kết quả so, số bản ghi sẽ thêm và sẽ cập nhật theo loại (rửa xe: đơn, phiếu; nhà trọ: hợp đồng, hoá đơn, phiếu), các tài khoản sẽ thêm hoặc đổi |
| Nút | **Tải bản sao lưu**. Trang nạp: **Kiểm tra file** → xem kết quả so → **Nạp dữ liệu** (chỉ hiện khi có phần nạp được và đã chọn). Mỗi trang một nút chính |
| Kiểm tra | Mật khẩu đăng nhập bắt buộc cho cả tải và nạp; sai thì tính vào số lần sai của M01. Mật khẩu file từ 12 ký tự, gõ hai lần khi tải. Nạp phải gõ lại đúng tên tiệm |
| Câu nhắc | Ở phần Tải về: "Quên mật khẩu này thì không ai mở được file. Cất mật khẩu ở nơi khác với máy chứa file." và "File có thông tin khách hàng. Nên tải bằng máy tính." (có phần nhà trọ: "File có thông tin và ảnh CCCD của khách thuê...") |
| Trạng thái riêng | Chưa tải lần nào: "Chưa có bản sao lưu nào được tải về". Quá 7 ngày: cảnh báo "Đã N ngày chưa tải bản sao lưu". Tính riêng từng phần; tải Cả hai thì tính cho cả hai. Phần không nạp được: thẻ bị khoá, ghi lý do. File chỉ có một phần: chỉ hiện thẻ của phần đó. Đang tải, đang nạp: hiện tiến trình, khoá nút, nhắc không đóng trang. Mất mạng: không tải, không nạp được. Mất kết nối khi đang nạp: "Đang kiểm tra kết quả", có mạng thì hỏi lại máy chủ, không tự nạp lần nữa. Nạp xong rửa xe hoặc cả hai: "Đã nạp xong, mời đăng nhập lại"; chỉ nhà trọ: "Đã nạp xong". Máy khác đang ghi lúc nạp: "Hệ thống đang nạp dữ liệu, thử lại sau ít phút" |
| Máy tính | Nội dung một cột giữa trang |

### M27: Khoản chi

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Biết mỗi loại đã chi bao nhiêu, ví dụ tiền điện, đi chợ, nhập nhớt (F53); chủ tiệm |
| Bố cục | Chuyển Theo danh mục / Theo hàng hoá / Khoản chi → thời gian → thẻ tổng (tổng chi, số loại) → danh sách loại, chi nhiều nhất trước |
| Dữ liệu | Mỗi loại: tên, số tiền, số phiếu, tỷ trọng. Cách tính theo quy tắc 22 mục 6.1 |
| Nút | **Một loại** → mở các phiếu của loại đó ngay bên dưới. **Phiếu** → chi tiết phiếu, nút quay lại về đúng báo cáo và kỳ đang xem. **Xuất** → M19 |
| Kiểm tra | Chỉ có bộ lọc thời gian |
| Trạng thái riêng | Không có: "Không có khoản chi trong thời gian này" |
| Máy tính | Bộ lọc bên trái, danh sách bên phải như M15 |

### M28: Thùng rác

| Mục | Nội dung |
|---|---|
| Mục đích, người dùng | Khôi phục mục xoá nhầm (F54); cấp cao nhất, Quản trị, chủ tiệm. Mở từ **Thêm → Thùng rác** |
| Bố cục | Câu báo hạn 30 ngày → hàng nút lọc theo loại → danh sách, mới xoá trước → tài khoản đã xoá (cấp cao nhất, Quản trị) |
| Dữ liệu | Loại, tên hoặc mã; giờ xoá, người xoá, hạn khôi phục |
| Nút | **Khôi phục** → bảng ảnh hưởng, xác nhận. **Xoá hẳn** (cấp cao nhất, Quản trị) → gõ lại tên |
| Trạng thái riêng | Trống: "Thùng rác trống". Chủ tiệm khôi phục mục đã dùng: báo chỉ cấp cao nhất và Quản trị làm được |
| Máy tính | Nội dung một cột |

---

## 8. Hướng dẫn giao diện `[ĐX]`

Không dùng logo, tên thương hiệu hay sao chép nguyên giao diện của phần mềm khác.

### 8.1 Màu

| Dùng cho | Mã màu |
|---|---|
| Màu chính: nút chính, tab đang chọn, liên kết | `#1565C0` |
| Nút **Tạo đơn** (menu dưới, menu ngang, M02, Tạo đơn mới ở M07): màu cam ở mọi nơi để dễ nhận ra | `#C2410C`, khi chạm `#9A3412` |
| Nền nhạt của mục đang chọn | `#E3F2FD` |
| Nền trang / nền thẻ | `#F5F7FA` / `#FFFFFF` |
| Chữ chính / chữ phụ | `#1A1F26` / `#56606B` |
| Đường kẻ | `#D9DEE4` |
| Thành công, tiền vào | `#2E7D32` |
| Lỗi, tiền ra, huỷ | `#C62828` |
| Cảnh báo, chữ / nền | `#7A4B00` / `#FFF3D6` |

Không chỉ dùng màu để phân biệt: tiền vào/ra luôn có dấu +/−, trạng thái luôn có chữ.

### 8.2 Chữ

Phông chung là **Be Vietnam Pro** (đủ dấu tiếng Việt, giấy phép OFL dùng thương mại được). File phông đi kèm app, không tải từ trang ngoài, nên vẫn hiện đúng khi mất mạng. Khi chưa tải xong phông thì tạm dùng phông có sẵn của thiết bị. Số tiền và số trong bảng cũng dùng Be Vietnam Pro. Chữ số của phông này không rộng bằng nhau (số 1 hẹp hơn số 8) nên cột số chỉ gần thẳng; số luôn căn phải (8.4) để chữ số cuối nằm cùng một mép.

| Loại | Điện thoại | Máy tính |
|---|---:|---:|
| Số tiền chính (phải trả, tiền thối) | 32 px đậm | 32 px đậm |
| Tiêu đề màn | 22 px đậm | 24 px đậm |
| Tên hàng hoá, số tiền dòng | 17 px đậm vừa | 16 px |
| Nội dung | 16 px | 15 px |
| Phụ chú | 14 px | 13 px |

Tên trang có vạch đứng màu chính ở trước, cao hết cả dòng ghi chú nhỏ bên dưới. Tiêu đề nhỏ trong trang (ví dụ Khoản thanh toán, Lịch sử) có vạch mảnh hơn, cao bằng chữ. Áp dụng cho cả rửa xe và phòng trọ.

### 8.3 Nút và ô nhập

- Vùng bấm tối thiểu 48 × 48 px; cách nhau ít nhất 8 px.
- Nút chính cao 52 px, nền xanh, cố định ở dưới trên điện thoại. Mỗi màn chỉ một nút chính. Form ngắn (M01, Đổi mật khẩu) để nút ngay dưới ô cuối, không cố định dưới, vì bàn phím dễ che nút cố định.
- Nút, ô nhập, thẻ và mục menu bo góc 12 px cho mềm mại.
- Nút nguy hiểm (huỷ, xoá, khoá): viền và chữ đỏ, đặt xa nút chính, luôn hỏi xác nhận. `[YC]` Trang hàng hoá, danh mục, phòng, cài đặt nhà trọ: mọi nút của trang chung một hàng, máy tính ngang tên trang, điện thoại ngay dưới tên trang; nút chính đứng đầu, nút xoá đứng cuối hàng. Trang người dùng, quản lý nhà trọ: nút chính ở đầu trang, nút nguy hiểm ở cuối cùng.
- Ô tiền và số lượng mở bàn phím số; ô số lượng có dấu thập phân. Chạm vào ô thì chọn hết số cũ.
- Ô bắt buộc có dấu * đỏ.

### 8.4 Bảng

- Chữ căn trái, số căn phải; tiêu đề cột dính khi cuộn.
- Dòng tổng ở **đầu bảng**, nền `#FFF8E1`, chữ đậm. Báo cáo M15–M17 thay dòng tổng bằng thẻ tổng phía trên bảng; file xuất vẫn có dòng tổng (10.1).
- Chỗ bấm được có màu xanh; cả dòng đều bấm được.
- Cột đang sắp xếp có mũi tên lên hoặc xuống.
- Danh sách dài trên máy tính: mỗi trang **vừa một màn, không cuộn**; số dòng tự tính theo chiều cao cửa sổ. Thanh chuyển trang ở dưới, đứng yên cả khi trang cuối ít dòng: câu "Đang xem 51–100 trong 151 ...", nút **Đầu**, **Trước**, ô gõ số trang, **Sau**, **Cuối**. Danh sách theo ngày (M08, M12) thay tiêu đề ngày bằng cột ngày giờ trong dòng. Điện thoại cuộn và bấm **Xem thêm**. Nhật ký (M20) giữ **Xem thêm**

### 8.5 Định dạng

| Loại | Hiển thị | Ghi chú |
|---|---|---|
| Tiền | 1.500.000đ | Ô nhập tự chèn dấu chấm; bảng có thể bỏ "đ" nếu tiêu đề đã rõ |
| Tiền âm | −385.000đ | Chữ đỏ |
| Số lượng | 5,5 | Bỏ số 0 thừa: 1,000 hiện 1 |
| Phần trăm | 10% hoặc 33,33% | |
| Ngày | 02/12/2026 | |
| Ngày giờ | 02/12/2026 13:46 | Giờ 24; màn hẹp có thể bỏ năm nếu đã hiện ở bộ lọc |
| Thời gian chờ | 25 phút, 1 giờ 10 phút, 2 ngày | |

### 8.6 Bố cục theo thiết bị

| Bề rộng | Bố cục |
|---|---|
| Dưới 768 px | Một cột, menu dưới, bảng trượt |
| 768–1.199 px | Như điện thoại, nội dung rộng hơn; M03 có hai cột |
| Từ 1.200 px | Menu ngang, bộ lọc bên trái, bảng bên phải |

Thiết kế kiểm tra ở bề rộng nhỏ nhất 360 px và khi người dùng phóng chữ 130%. Khi phóng chữ, tên trang, số tiền lớn, nhãn menu, tab và nút ngày chỉ lớn tới mức còn vừa bề ngang màn; nội dung, ô nhập và câu báo lỗi vẫn lớn theo cài đặt. Không chữ nào co xuống dưới 12 px.

### 8.7 Câu chữ

- Trên giao diện gọi là **hàng hoá** (gồm cả dịch vụ), không gọi "sản phẩm".
- Ngắn, nói rõ việc cần làm: "Nhập giá bán", không viết "Dữ liệu không hợp lệ".
- Nút ghi đúng việc sẽ xảy ra: "Xác nhận huỷ", không ghi "OK".
