# PROMPT: Tạo tài liệu thiết kế app quản lý rửa xe và đơn hàng

> **Đã được thay thế.** Cả hai bước đã làm xong. Nội dung đúng hiện nay nằm ở [tai-lieu-thiet-ke](tai-lieu-thiet-ke/00-MUC-LUC.md). File này chỉ giữ để tra cứu; một số giá trị đã cũ, ví dụ Q3. Không chạy lại prompt này.

## Vai trò và nhiệm vụ

Bạn là chuyên viên phân tích nghiệp vụ kiêm nhà thiết kế sản phẩm, có kinh nghiệm với phần mềm bán hàng (POS) cho cửa hàng nhỏ ở Việt Nam.

Hãy dùng thông tin bên dưới để viết **tài liệu thiết kế app quản lý rửa xe và đơn hàng**. Tài liệu phải đủ rõ để chủ tiệm đọc và duyệt được, và để người thiết kế giao diện cùng lập trình viên làm theo mà không phải đoán. Chưa viết code.

Làm theo 2 bước ở mục 10: **bước 1 chỉ viết bản tóm tắt rồi dừng lại chờ tôi duyệt**, bước 2 mới viết tài liệu đầy đủ.

**Nhãn nguồn của từng yêu cầu:**

| Nhãn | Ý nghĩa | Cách xử lý |
|---|---|---|
| `[YC]` | Chủ tiệm yêu cầu trực tiếp | Bắt buộc có, không tự ý bỏ |
| `[ẢNH]` | Thấy trong ảnh/video tham chiếu | Làm theo cách hoạt động, được phép làm gọn hơn |
| `[ĐX]` | Đề xuất thêm, chưa được chủ tiệm xác nhận | Giữ nhãn trong tài liệu để tôi duyệt |

Nếu các nguồn mâu thuẫn, ưu tiên theo thứ tự: mục 1 → `[YC]` → `[ẢNH]` → `[ĐX]`. Báo cho tôi biết chỗ mâu thuẫn.

---

## 1. Thông tin chung và các quyết định (SỬA Ở ĐÂY TRƯỚC)

Cột "Giá trị đang dùng" là giả định tạm. Sửa trực tiếp vào cột này; nội dung ở đây được ưu tiên hơn các mục sau.

### 1.1 Thông tin chung

| Mục | Giá trị đang dùng |
|---|---|
| Tên app | [Chưa đặt] |
| Tên tiệm | [Điền tên tiệm] |
| Thiết bị | Điện thoại để bán hàng; máy tính để xem, in và xuất báo cáo |
| Nền tảng | Web app dùng chung cho điện thoại và máy tính, cài được ra màn hình chính |
| Số chi nhánh | 1 (không hiện bộ lọc chi nhánh) |
| Người dùng | Chủ tiệm và thu ngân |
| Ngôn ngữ, tiền tệ | Tiếng Việt, VNĐ, không có số lẻ dưới 1 đồng |
| Giờ tính ngày | Giờ Việt Nam, từ 00:00 đến 23:59 |
| Màu chủ đạo | Xanh dương, nền sáng |
| Công nghệ, ngân sách, thời hạn | [Chưa chốt] |

### 1.2 Các điểm cần chủ tiệm quyết định

| # | Câu hỏi | Giá trị đang dùng |
|---|---|---|
| Q1 | "Cái này mình cũng tự tạo được" là tự tạo gì: hình thức thanh toán, tài khoản ngân hàng, hay thứ khác? | Tự tạo được cả hình thức thanh toán và tài khoản ngân hàng |
| Q2 | Một đơn có được trả một phần tiền mặt, một phần chuyển khoản không? | Có |
| Q3 | Có bán luôn cà phê, nước uống trong app này không? (Báo cáo tham chiếu có cả cà phê và rửa xe) | Không tạo sẵn; chủ tiệm có thể tự thêm thư mục |
| Q4 | Thư mục có thư mục con không? (Báo cáo tham chiếu có "Rửa xe > Vá vỏ") | Không, chỉ 1 cấp, vì chủ tiệm liệt kê các thư mục ngang hàng |
| Q5 | Có cần sơ đồ khoang rửa, giống sơ đồ bàn trong ảnh 1 không? | Không; dùng danh sách đơn đang chờ |
| Q6 | Có lưu biển số, tên, số điện thoại khách không? | Có ô nhập, không bắt buộc; để trống thì ghi "Khách lẻ" |
| Q7 | Có cho khách nợ không? | Không; phải thu đủ mới hoàn tất đơn |
| Q8 | Có quản lý tồn kho và giá vốn không? | Chưa có ở bản đầu |
| Q9 | Có trả hàng từng phần không? | Chưa có ở bản đầu; đơn sai thì huỷ cả đơn và tạo lại |
| Q10 | Có ghi các khoản thu, chi ngoài đơn hàng không (điện, nước, lương)? | Có |
| Q11 | Thu ngân được xem và làm những gì? | Tạo đơn, thu tiền, xem đơn trong ngày. Không huỷ đơn đã thanh toán, không xem sổ quỹ và báo cáo |
| Q12 | Có cần in hoá đơn, mã QR chuyển khoản không? | Chưa có ở bản đầu |
| Q13 | Có cần dùng khi mất mạng không? | Không; báo mất mạng và giữ lại đơn đang nhập |
| Q14 | Có cần hoá đơn điện tử, thuế không? | Ngoài phạm vi bản đầu; chủ tiệm tự xác nhận nghĩa vụ thuế |

---

## 2. Bài toán và phạm vi

Tiệm rửa xe bán cả **dịch vụ** (rửa xe, vá vỏ...) và **hàng hoá** (nhớt, nước kính, phụ tùng...). Chủ tiệm cần một app gọn hơn các phần mềm bán hàng phổ thông, tập trung vào 4 việc:

1. Tạo đơn và thu tiền nhanh.
2. Tự quản lý thư mục, sản phẩm, dịch vụ và giá.
3. Biết trong ngày có những đơn nào, doanh thu bao nhiêu, quỹ còn bao nhiêu.
4. Xem doanh thu từ thư mục đến từng sản phẩm, rồi đến từng hoá đơn.

Nguyên tắc: thao tác ít bước, chữ và nút đủ lớn để dùng khi đang làm việc, không đưa vào tính năng không cần.

**Không làm ở bản đầu:** tồn kho, giá vốn/lợi nhuận, nhiều chi nhánh, bán online, vay vốn, chat AI, kế toán thuế, tích điểm.

---

## 3. Tư liệu tham chiếu

Ảnh nằm trong thư mục `image-thamchieu`, video nằm trong `video-mota`. Tên file bắt đầu bằng mã ở cột 2. Nếu không mở được file, hãy dùng phần mô tả này. Chỉ học cách hoạt động, **không sao chép logo, tên thương hiệu hay nguyên giao diện** của KiotViet và Sapo. Không đưa tên cửa hàng hoặc số tài khoản trong ảnh vào tài liệu.

| # | Mã đầu file | Nội dung nhìn thấy | Áp dụng |
|---|---|---|---|
| 1 | `1796216750608` | Lưới bàn; tab Tất cả / Sử dụng / Còn trống; bàn đang dùng được tô xanh, có thời gian và số tiền | Chỉ dùng nếu Q5 = Có |
| 2 | `1796216750614` | Màn chọn món: tìm kiếm, nút +, hàng tab nhóm cuộn ngang, danh sách có ảnh, tên, giá, nút + | Mẫu chính cho màn tạo đơn |
| 3 | `1796216762059` | Tổng quan: Hôm nay / Tuần này / Tháng này, thẻ doanh thu, tổng đơn, giá trị đơn trung bình, biểu đồ, thao tác nhanh "Tạo đơn hàng", thanh menu dưới | Mẫu cho màn Tổng quan |
| 4 | `1796216829211` | Form tạo món: tên và nhóm bắt buộc, mã tự sinh, giá vốn, giá bán, báo lỗi đỏ, nút Lưu cố định ở dưới | Rút gọn thành form sản phẩm |
| 5 | `1796217044034` | Sửa dòng hàng: ghi chú, nút − 1 +; bảng trượt có Giá bán, Giảm giá (VNĐ hoặc %), Giá mới | Mẫu cho sửa giá và giảm giá trong đơn |
| 6 | `1796217225432` | Danh sách hoá đơn: lọc "Hôm nay", tổng tiền và số hoá đơn ở trên; mỗi dòng có mã, giờ, khách, số tiền, hình thức thanh toán | Mẫu cho danh sách đơn |
| 7 | `1796217245084` | Sổ quỹ: tab Tiền mặt / Ngân hàng / Tổng quỹ; Đầu kỳ, Tổng thu, Tổng chi, Cuối kỳ; danh sách giao dịch; nút + | Mẫu cho sổ quỹ |
| 8 | `1796217296815` | Chi tiết sổ quỹ: tổng quỹ, tiền mặt, ngân hàng, từng tài khoản, nút Thêm tài khoản | Mẫu cho chi tiết quỹ. Bỏ quảng cáo vay vốn |
| 9 | `1796218023410` | Chọn thời gian: Toàn thời gian, Hôm nay, Hôm qua, 7 ngày qua, Tháng này, Tháng trước, Tuỳ chỉnh | Bộ lọc thời gian dùng chung |
| 10 | `1796220950701` | Máy tính: báo cáo theo nhóm hàng; bộ lọc bên trái; nút tải xuống và in; dòng tổng ở đầu bảng | Báo cáo cấp 1 |
| 11 | `1796220992513` | Các sản phẩm trong nhóm Rửa xe | Báo cáo cấp 2 |
| 12 | `1796221030754` | Các hoá đơn có sản phẩm "Trọn gói 5 chỗ" | Báo cáo cấp 3 |
| Video | `1796221091700` | Dài khoảng 16 giây: mở báo cáo nhóm → bấm nhóm "Cà Phê" → ra 6 sản phẩm → bấm mã sản phẩm → ra các hoá đơn chứa sản phẩm đó (2 trang); bộ lọc vẫn hiện bên trái | Luồng xem báo cáo 3 cấp |

---

## 4. Yêu cầu chức năng

### 4.1 Thư mục và sản phẩm/dịch vụ

- `[YC]` Tạo được nhiều thư mục. Danh sách ban đầu: **Rửa xe, Vá vỏ, Nước hoa, Phụ tùng, Nhớt, Mỡ, Nước mát, Dịch vụ khác**.
- `[YC]` Trong mỗi thư mục có nút **Thêm mới sản phẩm**, gồm **tên, giá, giảm giá**. Người dùng tự nhập.
- `[YC]` Mở được phần quản lý thư mục và thêm sản phẩm ngay từ menu tạo đơn; thêm xong quay lại đúng đơn đang nhập.
- `[ĐX]` Thư mục: thêm, đổi tên, sắp xếp, ẩn. Không xoá được thư mục còn sản phẩm.
- `[ĐX]` Sản phẩm: mã tự sinh (ví dụ SP000001), đơn vị tính (lần, lít, cái...), ảnh không bắt buộc, trạng thái đang bán/ngừng bán.
- `[ĐX]` Công tắc **Cho phép số lượng lẻ** cho từng sản phẩm. Mặc định tắt; bật cho nhớt, nước kính và các sản phẩm bán theo lít.
- `[ĐX]` Sản phẩm đã phát sinh đơn thì chỉ ngừng bán, không xoá hẳn.

| Trường | Bắt buộc | Quy tắc |
|---|---|---|
| Tên | Có | Không để trống; cảnh báo nếu trùng tên trong cùng thư mục |
| Thư mục | Có | Tự điền thư mục đang mở |
| Giá bán | Có | Số nguyên từ 0 trở lên |
| Giảm giá mặc định | Không | VNĐ hoặc %; không vượt giá bán hoặc 100% |
| Đơn vị, ảnh, số lượng lẻ | Không | Theo mô tả trên |

### 4.2 Tạo đơn hàng

- `[YC]` Nhập liệu theo đơn hàng. Có nút **Tạo đơn hàng** nổi bật.
- `[YC][ẢNH]` Bấm vào thì mở menu chọn hàng như ảnh 2: tab thư mục, tìm kiếm, danh sách tên và giá, nút + để thêm.
- `[YC]` Khi chọn sản phẩm/dịch vụ, phần **giảm giá hiện lên và chỉnh được cho riêng đơn đó**, không làm đổi giá gốc.
- `[ẢNH]` Giảm giá theo VNĐ hoặc %. Nhập mức giảm thì tự tính giá mới; nhập giá mới thì tự tính mức giảm.
- `[YC]` Số lượng nhập được số lẻ, ví dụ **5.5**, dùng cho nhớt và nước kính.
- `[ĐX]` Ô số lượng nhận cả "5.5" và "5,5", hiển thị "5,5", tối đa 3 chữ số thập phân và phải lớn hơn 0. Ô này không dùng dấu phân cách hàng nghìn. Có nút −/+ và bàn phím số.
- `[ĐX]` Ghi chú cho từng dòng; giảm giá cho cả đơn; biển số và thông tin khách không bắt buộc.
- `[ĐX]` Lưu tạm đơn khi xe đang rửa, mở lại để thêm hàng hoặc thu tiền.
- `[ẢNH]` Mã hoá đơn tự sinh, không trùng (ví dụ HD000001).

### 4.3 Thanh toán

- `[YC]` Có **tiền mặt** và **chuyển khoản**.
- `[YC, cách hiểu tại Q1]` Tự tạo thêm hình thức thanh toán và tài khoản nhận tiền.
- `[ĐX]` Mỗi hình thức gắn với một quỹ: tiền mặt hoặc một tài khoản ngân hàng cụ thể. Chọn chuyển khoản thì chọn tài khoản, có sẵn tài khoản mặc định.
- `[ĐX]` Thanh toán kết hợp: hiện số còn thiếu khi nhập từng khoản.
- `[ĐX]` Khách đưa dư tiền mặt thì hiện tiền thối; sổ quỹ chỉ ghi số tiền thực giữ lại. Không nhận chuyển khoản vượt số phải thu.
- `[ĐX]` Bấm hoàn tất nhiều lần hoặc mạng chậm cũng không tạo trùng đơn và giao dịch quỹ.

### 4.4 Danh sách đơn hàng

- `[YC]` Xem các đơn trong ngày, có **tổng doanh thu ở phía trên**.
- `[YC]` Có mốc thời gian ở phía trên để chọn xem một ngày bất kỳ.
- `[ẢNH]` Mặc định "Hôm nay"; hiện tổng tiền, số đơn và danh sách theo ngày, mới nhất trước.
- `[ĐX]` Tìm theo mã đơn, biển số, khách; lọc theo trạng thái và hình thức thanh toán.
- `[ĐX]` Chi tiết đơn có hàng hoá, số lượng, đơn giá, giảm giá, các khoản thanh toán, người tạo và lịch sử thay đổi.

### 4.5 Sổ quỹ

- `[YC]` Xuất báo cáo quỹ chi tiết cho **tiền mặt**, **tài khoản** và **tổng cả hai**.
- `[YC]` Có bộ chọn thời gian phía trên.
- `[ẢNH]` 3 tab: Tiền mặt / Ngân hàng / Tổng quỹ. Mỗi tab có đầu kỳ, tổng thu, tổng chi, cuối kỳ và danh sách giao dịch. Có trang chi tiết từng tài khoản.
- `[ĐX]` Đơn thanh toán xong tự tạo phiếu thu, bấm vào mở được hoá đơn.
- `[ĐX]` Tạo phiếu thu/chi thủ công: loại, quỹ, số tiền, lý do, thời gian, người tạo.
- `[ĐX]` Nhập số dư ban đầu cho mỗi quỹ. Chuyển tiền giữa hai quỹ không làm thay đổi tổng quỹ và không tính vào thu/chi của Tổng quỹ.

### 4.6 Báo cáo doanh thu 3 cấp

- `[YC]` Có báo cáo **theo thư mục** và **theo chi tiết hàng hoá**. Mở được báo cáo hàng hoá trực tiếp, không bắt buộc đi qua thư mục.
- `[YC]` Bấm thư mục → ra sản phẩm trong thư mục. Bấm sản phẩm → ra các hoá đơn có sản phẩm đó.
- `[ĐX]` Bấm hoá đơn → mở chi tiết hoá đơn.

| Cấp | Cột | Dòng tổng |
|---|---|---|
| 1. Thư mục | Thư mục, SL bán, Doanh thu thuần | Số thư mục và tổng các cột |
| 2. Hàng hoá | Mã hàng, Tên hàng, SL bán, Doanh thu thuần | Số mặt hàng và tổng các cột |
| 3. Hoá đơn của một hàng hoá | Mã hoá đơn, Thời gian, SL, Giá trị niêm yết, Doanh thu thuần, Chênh lệch | Số hoá đơn và tổng các cột |

- `[ẢNH]` Bản tham chiếu còn có SL trả, Giá trị trả và cột Doanh thu trước khi trừ hàng trả. Chỉ thêm các cột này nếu Q9 = Có.
- `[ĐX]` Giữ nguyên khoảng thời gian khi đi xuống và quay lại. Luôn hiện đường dẫn, ví dụ "Báo cáo > Rửa xe > Trọn gói 5 chỗ".
- `[ĐX]` Cấp 3 chỉ tính phần tiền của sản phẩm đang xem, không lấy tổng cả hoá đơn.
- `[ĐX]` Mặc định sắp xếp doanh thu từ cao xuống thấp; bấm tiêu đề cột để đổi.

### 4.7 Thời gian và xuất file

- `[ẢNH]` Lựa chọn nhanh: Hôm nay, Hôm qua, 7 ngày qua, Tháng này, Tháng trước, Toàn thời gian, Tuỳ chỉnh. `[ĐX]` Thêm Tuần này, tính từ thứ Hai.
- `[ĐX]` Tuỳ chỉnh chọn được một ngày hoặc từ ngày đến ngày, tính cả ngày đầu và ngày cuối.
- `[YC]` Xuất được báo cáo quỹ. `[ĐX]` Xuất được cả báo cáo doanh thu; định dạng Excel và PDF.
- `[ĐX]` File có tên tiệm, tên báo cáo, khoảng thời gian, thời điểm lập, dòng tổng. Số liệu phải khớp màn hình theo cùng bộ lọc.
- `[ĐX]` File Excel quỹ có 3 sheet: Tiền mặt, Tài khoản, Tổng hợp. Cột chi tiết: thời gian, mã phiếu, nội dung, mã hoá đơn, quỹ, thu, chi, người tạo.

### 4.8 Tổng quan `[ĐX]`, dựa theo ảnh 3

Hôm nay / Tuần này / Tháng này; doanh thu, số đơn, giá trị đơn trung bình; nút Tạo đơn hàng; các đơn đang chờ. Biểu đồ doanh thu là phần có thể bỏ.

---

## 5. Quy tắc tính toán `[ĐX]`

Các công thức này dùng thống nhất ở mọi màn hình và file xuất.

1. Giảm giá dòng tính trên **một đơn vị**. Giá mới = đơn giá − mức giảm; nếu giảm theo % thì làm tròn giá mới đến 1 đồng.
2. Giá trị niêm yết của dòng = làm tròn(số lượng × đơn giá gốc).
3. Thành tiền dòng = làm tròn(số lượng × giá mới).
4. Khách phải trả = tổng thành tiền các dòng − giảm giá cả đơn. Không được âm.
5. Giảm giá cả đơn chia cho các dòng theo tỷ lệ thành tiền. Phần lệch do làm tròn cộng vào dòng có thành tiền lớn nhất, để tổng luôn khớp.
6. Doanh thu thuần của dòng = thành tiền dòng − phần giảm giá đơn được chia.
7. Chênh lệch = giá trị niêm yết − doanh thu thuần.
8. Doanh thu ghi vào thời điểm thanh toán xong. Đơn lưu tạm và đơn đã huỷ không tính doanh thu.
9. Cuối kỳ = đầu kỳ + tổng thu − tổng chi. Tổng quỹ = tiền mặt + tất cả tài khoản.
10. **Doanh thu khác với tổng thu quỹ**: phiếu thu khác và số dư đầu kỳ không phải doanh thu.
11. Dòng hàng trong đơn lưu lại tên, thư mục, đơn giá và mức giảm lúc bán. Sửa sản phẩm về sau không làm đổi đơn và báo cáo cũ.
12. Huỷ đơn đã thanh toán: bắt buộc nhập lý do, giữ nguyên đơn để tra cứu, loại đơn khỏi doanh thu của ngày bán và tạo phiếu chi hoàn tiền vào ngày huỷ ở đúng quỹ đã nhận. Phiếu thu cũ không bị xoá.

**Ví dụ phải tính đúng:**

| Dòng | SL | Đơn giá | Giảm | Giá mới | Niêm yết | Thành tiền | Giảm đơn được chia | Doanh thu thuần |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Trọn gói 7 chỗ | 1 | 100.000 | 10% | 90.000 | 100.000 | 90.000 | 4.286 | 85.714 |
| Nhớt (lít) | 5,5 | 280.000 | 10.000đ | 270.000 | 1.540.000 | 1.485.000 | 70.714 | 1.414.286 |
| **Tổng** | | | | | **1.640.000** | **1.575.000** | **75.000** | **1.500.000** |

Khách trả 500.000 tiền mặt và 1.000.000 chuyển khoản. Quỹ tiền mặt tăng 500.000, quỹ tài khoản tăng 1.000.000, doanh thu tăng 1.500.000. Tổng chênh lệch là 140.000.

---

## 6. Trạng thái đơn và phân quyền `[ĐX]`

Trạng thái: **Lưu tạm → Đã thanh toán → Đã huỷ**. Đơn lưu tạm cũng có thể huỷ. Đơn đã thanh toán không sửa trực tiếp.

| Việc | Chủ tiệm | Thu ngân |
|---|:---:|:---:|
| Tạo đơn, chỉnh giảm giá, thu tiền | Có | Có |
| Xem đơn trong ngày | Có | Có |
| Xem đơn các ngày khác | Có | Không |
| Thêm, sửa thư mục và sản phẩm | Có | Không |
| Huỷ đơn lưu tạm | Có | Có |
| Huỷ đơn đã thanh toán | Có | Không |
| Sổ quỹ, báo cáo, xuất file, cài đặt | Có | Không |

---

## 7. Màn hình cần thiết kế

Menu dưới trên điện thoại `[ĐX]`: **Tổng quan · Đơn hàng · Tạo đơn (nút giữa) · Sổ quỹ · Thêm**. Mục "Thêm" chứa Sản phẩm, Báo cáo và Cài đặt. Thu ngân chỉ thấy các mục được phép dùng. Trên máy tính dùng menu ngang; báo cáo có bộ lọc bên trái và bảng bên phải.

| Mã | Màn hình |
|---|---|
| M01 | Đăng nhập |
| M02 | Tổng quan |
| M03 | Tạo đơn: chọn sản phẩm/dịch vụ |
| M04 | Giỏ hàng/chi tiết đơn đang tạo |
| M05 | Sửa dòng hàng: số lượng, giảm giá, ghi chú |
| M06 | Thanh toán |
| M07 | Thanh toán thành công |
| M08 | Danh sách đơn hàng |
| M09 | Chi tiết đơn và huỷ đơn |
| M10 | Quản lý thư mục |
| M11 | Danh sách sản phẩm và form thêm/sửa |
| M12 | Sổ quỹ 3 tab |
| M13 | Chi tiết quỹ và tài khoản |
| M14 | Tạo phiếu thu/chi/chuyển quỹ |
| M15 | Báo cáo theo thư mục |
| M16 | Báo cáo theo hàng hoá |
| M17 | Các hoá đơn chứa một hàng hoá |
| M18 | Bộ chọn thời gian |
| M19 | Xuất báo cáo |
| M20 | Cài đặt: tiệm, người dùng, hình thức thanh toán, tài khoản |

Mỗi màn hình cần ghi: mục đích, người dùng, bố cục từ trên xuống, dữ liệu hiển thị, nút và kết quả khi bấm, kiểm tra dữ liệu nhập, các trạng thái đang tải/trống/lỗi/mất mạng, và khác biệt giữa điện thoại với máy tính. Kèm wireframe dạng chữ cho M03–M06, M08, M12 và M15–M17.

---

## 8. Dữ liệu cần mô tả

Tối thiểu gồm: Người dùng, Thư mục, Sản phẩm, Đơn hàng, Dòng đơn hàng, Hình thức thanh toán, Khoản thanh toán, Quỹ/Tài khoản, Giao dịch quỹ, Nhật ký thay đổi.

Nêu trường, kiểu dữ liệu, bắt buộc hay không, quan hệ, và sơ đồ ERD bằng Mermaid. Tiền lưu bằng số nguyên VNĐ; số lượng lưu bằng số thập phân chính xác 3 chữ số, không dùng float.

**Dữ liệu mẫu cho thư mục Rửa xe.** Giá là giá bình quân suy ra từ ảnh 11 (doanh thu ÷ số lượng), chủ tiệm cần kiểm tra lại trước khi dùng thật:

| Dịch vụ | Giá | Dịch vụ | Giá |
|---|---:|---|---:|
| Trọn gói 4 | 80.000 | Trọn gói 29-35 | 160.000 |
| Trọn gói 4 Taxi | 60.000 | Trọn gói 39 | 170.000 |
| Trọn gói 5 chỗ | 90.000 | Trọn gói 45-47 | 200.000 |
| Trọn gói 7 | 100.000 | Rửa ngoài 45-47 | 120.000 |
| Trọn gói 7 Taxi | 70.000 | Xe máy | 30.000 |
| Trọn gói 16 | 120.000 | Xịt gầm | 80.000 |
| Trọn gói 18 chỗ | 130.000 | Dịch vụ khác | 10.000 |

Ảnh ghi 16 mặt hàng nhưng chỉ thấy 14; 2 mặt hàng còn lại chưa biết. Giá nhớt 280.000/lít ở mục 5 chỉ là số minh hoạ.

---

## 9. Tiêu chí nghiệm thu tối thiểu

1. Tạo thư mục, thêm sản phẩm có tên, giá, giảm giá; sản phẩm xuất hiện ngay ở màn tạo đơn.
2. Nhập 5.5 hoặc 5,5 lít đều được hiểu là năm lít rưỡi và tính đúng tiền.
3. Chỉnh giảm giá trong đơn không làm đổi giá gốc của sản phẩm.
4. Đơn mẫu ở mục 5 cho đúng toàn bộ con số, kể cả khi trả bằng hai hình thức.
5. Tổng ở đầu danh sách đơn khớp với báo cáo theo thư mục và theo hàng hoá trong cùng thời gian.
6. Đi được từ thư mục → sản phẩm → hoá đơn → chi tiết hoá đơn; bộ lọc thời gian không bị mất và tổng các cấp khớp nhau.
7. Tiền mặt + tài khoản = tổng quỹ; file xuất khớp màn hình.
8. Chọn một ngày trong quá khứ thì danh sách và tổng số đều đổi theo.
9. Huỷ đơn đã thanh toán làm doanh thu và quỹ thay đổi đúng quy tắc 12.
10. Đổi tên, giá hoặc thư mục của sản phẩm không làm thay đổi báo cáo cũ.

---

## 10. Cách làm và kết quả cần trả về

### Bước 1: Bản tóm tắt để duyệt

Viết tối đa khoảng 2 trang, gồm:

1. App dùng để làm gì và cho ai.
2. Tính năng của bản đầu, chia theo `[YC]`, `[ẢNH]`, `[ĐX]`.
3. Những gì không làm ở bản đầu.
4. Luồng chính: tạo đơn → thanh toán → sổ quỹ và báo cáo.
5. Danh sách màn hình, mỗi màn hình một dòng.
6. Các câu hỏi còn mở ở mục 1.2, kèm giá trị đang dùng và ảnh hưởng nếu đổi.
7. Mâu thuẫn hoặc thiếu sót bạn phát hiện.

**Sau đó dừng lại và chờ tôi trả lời. Không viết bước 2 khi tôi chưa duyệt.** Khi tôi yêu cầu sửa, chỉ cập nhật phần liên quan và liệt kê những gì đã đổi.

### Bước 2: Tài liệu thiết kế đầy đủ

Sau khi tôi duyệt, viết tài liệu Markdown theo thứ tự:

1. Tổng quan, mục tiêu, phạm vi và các quyết định đã chốt
2. Người dùng và phân quyền
3. Sơ đồ chức năng và điều hướng
4. Luồng nghiệp vụ, kèm sơ đồ Mermaid: bán hàng, thanh toán kết hợp, huỷ đơn, báo cáo 3 cấp
5. Yêu cầu chức năng có mã (F01, F02...), nhãn nguồn, mức ưu tiên và tiêu chí nghiệm thu
6. Quy tắc tính toán và ví dụ số
7. Đặc tả từng màn hình và wireframe
8. Hướng dẫn giao diện: màu, cỡ chữ, nút, bảng, định dạng số và ngày
9. Mô hình dữ liệu và ERD
10. Mẫu báo cáo và file xuất
11. Yêu cầu phi chức năng: tốc độ, bảo mật, sao lưu, nhật ký
12. Trường hợp đặc biệt và cách xử lý lỗi
13. Kế hoạch theo giai đoạn: bản đầu, bản sau
14. Bảng đối chiếu: yêu cầu → màn hình → dữ liệu → tiêu chí nghiệm thu
15. Các điểm còn cần xác nhận

### Quy tắc viết

- Viết tiếng Việt dễ hiểu; giải thích thuật ngữ kỹ thuật ở lần dùng đầu tiên.
- Dùng thống nhất: "thư mục", "sản phẩm/dịch vụ", "đơn hàng"; "hoá đơn" là đơn hàng đã thanh toán.
- Hiển thị tiền dạng 1.500.000đ, số lượng dạng 5,5, ngày dạng 02/12/2026.
- Không tự thêm tính năng lớn. Ý tưởng mới đưa vào phần "bản sau" và gắn `[ĐX]`.
- Không tự coi câu hỏi còn mở là đã chốt.
- Nếu tài liệu quá dài, chia thành nhiều phần theo thứ tự trên và không rút gọn nội dung.

**Bây giờ hãy thực hiện Bước 1.**
