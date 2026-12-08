# Trang chủ tiệm duyệt

[Mục lục](00-MUC-LUC.md) · Phiên bản 1.9

Bạn chỉ cần đọc trang này. Đánh dấu vào ô ☐ hoặc trả lời bằng số câu, ví dụ: "N30 đổi, cho nhập giờ bán cũ". Chưa chắc thì để trống; để trống không có nghĩa là đồng ý.

## Đã chốt ngày 03/12/2026

| # | Nội dung | Bạn đã chọn |
|---|---|---|
| X12 | App riêng hay phần mềm có sẵn | Làm app riêng |
| X13 | Sao lưu | Dày hơn mỗi ngày. Tài liệu chọn sao lưu liên tục, mất tối đa khoảng 5 phút; nếu máy chủ không hỗ trợ thì 2 giờ một lần |
| N9 | Huỷ và tạo lại hoá đơn sai | Có, chỉ chủ tiệm; doanh thu tính vào ngày thanh toán lại |
| X2 | Công nghệ, máy chủ | C#, React; admin vận hành; ban đầu máy cá nhân, sau đó cloud hoặc VPS |
| X2 | Ngân sách | Dưới 3.000.000đ/năm nếu thuê cloud |
| Q4 | Danh mục con | Có |
| Q7 | Khách nợ | Có |
| Q8 | Tồn kho, giá vốn | Có |
| Q9 | Trả hàng từng phần | Không; huỷ cả đơn và tạo lại |
| Q10 | Thu, chi ngoài đơn hàng | Có |
| Q13 | Bán khi mất mạng | Tìm giải pháp; đã chọn cách ở N20–N22 |
| X14 | Bán thật ở đâu | Ngay trên máy cá nhân, lên VPS hoặc cloud sau |
| X3 | Chủ tiệm quên mật khẩu | Nhờ admin đặt lại |
| X15 | Cơ sở dữ liệu | PostgreSQL |
| X16, X17 | Nợ cũ của khách, nợ nhà cung cấp | Không đưa vào app |
| N8, N10–N19 | Các đề xuất trước | Đồng ý theo đề xuất; chi tiết ở [mục 15.3](05-van-hanh-va-ke-hoach.md#153-đang-làm-theo-đề-xuất-có-thể-đổi) |
| N23 | Tên miền, VPS | Tạm thời chạy local, chưa mua; đã thiết kế sẵn để dùng khi cần |
| N20–N22 | Bán khi mất mạng | App tự lưu trên máy, có mạng tự cập nhật; cúp điện thì ghi giấy rồi nhập tay |
| N24–N29 | Các đề xuất ở lần rà soát 1.7 | Tương tự N20–N22: làm như đề xuất ở phần B |

## A. Bổ sung khi có

Chưa có vẫn bắt đầu làm được.

| # | Câu hỏi | Đang làm theo | Trả lời |
|---|---|---|---|
| X1 | Tên app, tên tiệm | Để trống, nhập ở Cài đặt | ........ |
| X2 | Thời hạn | Chưa chốt | ........ |

## B. Giải pháp khi mất mạng và chạy trên máy cá nhân

**Tóm tắt:** máy chủ đặt ở tiệm nên nhà mạng hỏng thường vẫn bán được qua Wi-Fi. Máy tính hoặc Wi-Fi hỏng thì điện thoại vẫn bán, lưu đơn trên máy và tự gửi sau. Đơn chưa gửi sẽ **mất nếu mất điện thoại hoặc xoá app**. Xem thêm: [mục 4.10](01-tong-quan-va-nghiep-vu.md#410-luồng-bán-khi-mất-mạng-đx).

| # | Đề xuất | Đang làm theo | Vì sao | Trả lời |
|---|---|---|---|---|
| N20 | Mất mạng vẫn bán và thu đủ tiền; không ghi nợ, thu nợ, huỷ hoá đơn | Có | Giữ việc bán hàng; tránh sai nợ và quỹ | Đã đồng ý |
| N21 | Đơn bán lúc mất mạng tính doanh thu theo giờ bán | Có | Báo cáo đúng ngày bán; số của ngày cũ có thể tăng sau khi đồng bộ | Đã đồng ý |
| N22 | Cho thu tiền đơn lưu tạm khi mất mạng; nếu hai máy cùng thu thì chủ tiệm xử lý | Có | Xe đang rửa vẫn tính tiền được; có rủi ro thu hai lần nếu nhân viên không hỏi nhau | Đã đồng ý |

**Cúp điện:** ghi giấy, có điện lại thì chờ app đồng bộ xong rồi nhập tay từng đơn và ghi mã HD lên giấy. Mỗi đơn chỉ ghi ở một nơi.

| # | Còn cần bạn trả lời | Đang làm theo | Vì sao | Trả lời |
|---|---|---|---|---|
| N30 | Đơn ghi giấy hôm qua, hôm nay mới nhập thì doanh thu tính ngày nào? | Ngày nhập vào app | Đơn giản, không sửa lại sổ ngày cũ; nên nhập trong ngày | ☐ Đồng ý ☐ Đổi: ........ |

**Đề xuất sau lần rà soát (phiên bản 1.7), đã đồng ý:**

| # | Đề xuất | Đang làm theo | Vì sao | Trả lời |
|---|---|---|---|---|
| N24 | Đơn bán lúc mất mạng mà tiền thu khác số máy chủ tính | Thu dư 5.000đ: ghi thu khác. Thu thiếu 5.000đ: ghi thêm giảm giá | Quỹ luôn khớp tiền thật | Đã đồng ý |
| N25 | Thu ngân sửa tên, số điện thoại, biển số khách | Có, ghi nhật ký; chỉ bạn bật được "Cho phép nợ" | Sửa nhanh khi ghi sai | Đã đồng ý |
| N26 | Khoá nhân viên khi điện thoại của họ còn đơn chưa gửi | Bạn đăng nhập trên máy đó, gửi hộ rồi duyệt từng đơn | Không mất đơn, không tự tính doanh thu | Đã đồng ý |
| N27 | Đang gửi đơn ghi nợ thì mất mạng | Chờ có mạng để xác nhận, chưa báo thành công | Tránh ghi sai nợ | Đã đồng ý |
| N28 | Đăng xuất khi đang nhập dở đơn | Phải chọn Lưu tạm hoặc Bỏ đơn | Không để dữ liệu khách lại trên máy | Đã đồng ý |
| N29 | Tồn kho ban đầu | Nhập số đếm thực tế, lỡ bán trước vẫn nhập được | Không bị kẹt khi quên nhập | Đã đồng ý |

**Bạn cần chuẩn bị:** bộ lưu điện cho máy tính và bộ phát Wi-Fi, sổ giấy. Admin cài chứng chỉ lên từng điện thoại bán hàng một lần. Chưa cần mua tên miền hay VPS. Danh sách đầy đủ ở [mục 16.3](06-cong-nghe-va-trien-khai.md#163-giai-đoạn-a-máy-tính-cá-nhân).

## C. Xem màn hình chính

Đây là bản phác bố cục, chưa phải hình thức cuối cùng. Các khung được chép từ [phần 3](03-man-hinh-va-giao-dien.md); khi sửa, sửa ở phần 3 trước rồi chép lại vào đây.

### M03: Tạo đơn, chọn hàng hoá/dịch vụ

Chọn dịch vụ và hàng hoá. Chi tiết: [M03](03-man-hinh-va-giao-dien.md#m03-tạo-đơn-chọn-hàng-hoádịch-vụ).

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

☐ Đồng ý  ☐ Cần sửa: ................................

### M04: Giỏ hàng/chi tiết đơn đang tạo

Kiểm tra đơn trước khi thu tiền. Chi tiết: [M04](03-man-hinh-va-giao-dien.md#m04-giỏ-hàngchi-tiết-đơn-đang-tạo).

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

☐ Đồng ý  ☐ Cần sửa: ................................

### M06: Thanh toán

Thu tiền mặt, chuyển khoản hoặc cả hai. Chi tiết: [M06](03-man-hinh-va-giao-dien.md#m06-thanh-toán).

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

☐ Đồng ý  ☐ Cần sửa: ................................

### M08: Danh sách đơn hàng

Xem đơn và doanh thu trong ngày. Chi tiết: [M08](03-man-hinh-va-giao-dien.md#m08-danh-sách-đơn-hàng).

```text
+--------------------------------------+
| Đơn hàng                        🔍   |
| [ Hôm nay 01/12/2026 v ]   [ Lọc ]   |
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

☐ Đồng ý  ☐ Cần sửa: ................................

### M12: Sổ quỹ 3 tab

Xem tiền vào, ra và còn lại. Chi tiết: [M12](03-man-hinh-va-giao-dien.md#m12-sổ-quỹ-3-tab).

```text
+--------------------------------------+
| Sổ quỹ                      [ Xuất ] |
| [ Hôm nay 01/12/2026 v ]   [ Lọc ]   |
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

☐ Đồng ý  ☐ Cần sửa: ................................

### M15: Báo cáo theo danh mục (cấp 1)

Xem doanh thu từng danh mục; bấm vào để xem sâu hơn. Chi tiết: [M15](03-man-hinh-va-giao-dien.md#m15-báo-cáo-theo-danh-mục-cấp-1).

```text
Máy tính:
+------------------+-----------------------------------------+
| BÁO CÁO          | Báo cáo > Theo danh mục     [Xuất] [In]  |
| (•) Theo danh mục | Từ 01/12/2026 đến 01/12/2026            |
| ( ) Theo hàng hoá+---------------+---------+---------------+
|                  | Danh mục       | SL bán  | DT thuần  v   |
| THỜI GIAN        +---------------+---------+---------------+
| [ Hôm nay     v] | Tổng: 2       |     6,5 |   1.500.000đ  |
| Từ [01/12/2026]  +---------------+---------+---------------+
| Đến[01/12/2026]  | Nhớt        > |     5,5 |   1.414.286đ  |
| [ Xem ]          | Rửa xe      > |       1 |      85.714đ  |
+------------------+---------------+---------+---------------+
```

☐ Đồng ý  ☐ Cần sửa: ................................

## D. Trả lời trước khi dùng thật

| # | Câu hỏi | Đang làm theo | Trả lời |
|---|---|---|---|
| X4 | Két và tài khoản rửa xe có tách khỏi cà phê không? | Tách riêng; nếu chung thì số dư app không khớp thực tế | ........ |
| X5 | Nước kính để ở danh mục nào? | Nước mát | ........ |
| X6 | Nước kính và nước mát bán theo lít, chai hay cả hai? | Nước kính theo lít | ........ |
| X7 | Phụ thu: mỗi lần tự nhập giá có đúng không? | Có, gợi ý 10.000đ | ........ |
| X8 | 13 giá rửa xe ở [mục 9.5](04-du-lieu-va-bao-cao.md#95-dữ-liệu-ban-đầu) có đúng không? Còn 2 dịch vụ nào? | Giá suy ra từ ảnh báo cáo | ........ |
| X9 | Giá nhớt, nước kính và hàng hoá còn lại | Chờ bạn nhập | ........ |
| X10 | Số dư ban đầu và ngày bắt đầu của từng quỹ | Chờ bạn nhập | ........ |
| X11 | Nghĩa vụ hoá đơn điện tử và thuế | Bạn hỏi kế toán hoặc cơ quan thuế | ........ |

## E. Các đề xuất còn lại

Xem nhanh Q1–Q14 và B1–B14 ở [mục 1.6](01-tong-quan-va-nghiep-vu.md#16-các-quyết-định), N1–N7 ở [mục 15.3](05-van-hanh-va-ke-hoach.md#153-đang-làm-theo-đề-xuất-có-thể-đổi).

**Mới ở phiên bản 1.9 (04/12/2026):** N31–N34, cách app xử lý khi bấm gửi nhiều lần hoặc hai máy làm cùng lúc. Ví dụ: phiếu đã ghi 500.000đ thì không lặng lẽ đổi thành 300.000đ; hai máy cùng huỷ một phiếu nhập chỉ trừ kho một lần. Xem lý do ở [mục lục](00-MUC-LUC.md). Muốn đổi câu nào thì ghi số câu đó: ................................
