# Kế hoạch: giai đoạn 4, báo cáo và bán khi mất mạng

Ngày: 07/12/2026. Trạng thái: **xong phần code và đã rà** ([rà soát](2026-12-07-ra-soat-giai-doan-4.md)); còn thử bằng tay NT21–NT25.

Yêu cầu (mục 13.1, bản 1.25): F29–F33, F35, F43, F47 (phần A, báo cáo); F48, F49 (phần B, ngoại tuyến). Xong khi: NT05, NT06, NT07 phần file xuất, NT10, NT15, NT18, NT20, NT21–NT25.

Việc mang sang từ giai đoạn trước: M08 phần nợ (rà GĐ3), thu thiếu ở đơn giảm % (T39), chặn đăng xuất khi còn đơn chờ (N28).

Bảng dữ liệu đã có từ giai đoạn 1 (`pending_orders`, cột ngoại tuyến của `orders`, `devices`). Phần A chủ yếu là truy vấn đọc ở `Reports` (mục 3 thiết kế source base: chỉ đọc). Phần B thuộc `Sales` ở máy chủ và `offline-sync` ở React.

## 1. Quyết định (người dùng cho tự chốt theo đề xuất, 07/12/2026; cần người dùng xem lại)

| # | Câu hỏi | Chốt theo đề xuất | Vì sao |
|---|---|---|---|
| D1 | Thư viện tạo PDF | Không dùng thư viện. PDF và bản in tạo từ trang in của app (khổ A4, có số trang), người dùng chọn "Lưu thành PDF" trong hộp thoại in. Sửa M19, 10.1 (tài liệu 1.26, T50) | PDFsharp/MigraDoc từ bản 6.5 đổi sang AGPL, bản MIT cũ không còn được sửa; QuestPDF chỉ miễn phí có điều kiện doanh thu; iText là AGPL. Trang in còn dùng chung cho nút In |
| D2 | Thư viện tạo Excel | ClosedXML 0.105 (MIT, còn ra bản). Kéo theo SixLabors.Fonts bản 1.0 (Apache-2.0, NuGet chọn bản thấp nhất) | Excel cần lưu số dạng số, nhiều sheet, cố định dòng tổng (10.1) |
| D3 | Công tắc Hiện lợi nhuận | Máy chủ luôn gửi giá vốn, lợi nhuận trong API báo cáo (chỉ chủ tiệm); công tắc chỉ ẩn, hiện cột ở app và chọn cột của file xuất | API báo cáo đã chỉ cho chủ tiệm (bảng 2.2), không cần hai bản API |
| D4 | "Toàn thời gian" ở M18 | Gửi từ ngày 01/01/2000 (ngày sớm nhất máy chủ nhận); nút chỉ ghi "Toàn thời gian", không ghi ngày | Không cần thêm API tìm ngày có dữ liệu đầu tiên; kết quả như nhau |
| D5 | "Chưa có giá vốn" (6.6 quy tắc 3) | Dòng bán có biến động kho `SALE` mà giá vốn bằng 0 | Dòng đơn không lưu lúc bán có theo dõi kho hay không; biến động `SALE` của đơn cho biết điều đó |

## 2. Các bước

Mỗi bước app vẫn chạy được, commit riêng. Máy chủ trước, React sau.

### Phần A: báo cáo

| Bước | Làm | Kiểm tra |
|---|---|---|
| A1 | Máy chủ: báo cáo theo thư mục (cấp 1, có con và dòng "Trực tiếp"), theo hàng hoá (cấp 2, lọc thư mục lúc bán, tìm), hoá đơn chứa hàng hoá (cấp 3, theo trang, sắp xếp). Có giá vốn, lợi nhuận gộp. Chỉ chủ tiệm | NT05, NT06, NT10, NT15, NT18 lợi nhuận, NT20 |
| A2 | Máy chủ: tổng quan M02 (doanh thu, số hoá đơn, giá trị trung bình, 5 đơn chờ lâu nhất); thu ngân chỉ hôm nay | F35: hôm nay khớp M08 |
| A3 | React: M18 đủ mục nhanh (Tuần này, Tháng trước, Toàn thời gian) | NT08 |
| A4 | React: M15, M16, M17 (đường dẫn, giữ kỳ, sắp xếp, công tắc lợi nhuận) | NT05, NT06 phía app |
| A5 | React: M02 | F35 |
| A6 | M08 phần nợ: dòng "Còn nợ" chữ đỏ, lọc "Còn nợ", tổng "Trong đó còn nợ" | Rà GĐ3 |
| A7 | Xuất Excel: báo cáo quỹ 3 sheet (F29), doanh thu 3 cấp (F33), công nợ và tồn kho (F43, 10.6); M19 | NT07 file khớp màn hình |
| A8 | Trang in (A4, số trang) cho các báo cáo trên; nút In, PDF ở M19 | In A4 dọc không mất cột |

### Phần B: bán khi mất mạng

| Bước | Làm | Kiểm tra |
|---|---|---|
| B1 | Máy chủ: nhận đơn ngoại tuyến (giờ bán, mã tạm, thiết bị), kiểm tra vướng theo 4.10 quy tắc 5, tạo hoá đơn hoặc đơn chờ xử lý; giá khác thì ghi nhật ký | NT21, NT23 phía máy chủ |
| B2 | Máy chủ: danh sách đơn chờ xử lý, Ghi thành hoá đơn (lệch tiền theo quy tắc 8), Bỏ kèm lý do, gửi hộ | NT22, NT25 |
| B3 | React: hàng chờ trên máy (IndexedDB), đo lệch giờ, bán ngoại tuyến ở M06, chuyển sang chờ đồng bộ sau 15 giây, tự gửi theo thứ tự bán | NT21, NT23, NT24 |
| B4 | React: M25, dải ngoại tuyến có số đơn chờ, chặn đăng xuất khi còn đơn chờ (N28), số đơn chờ xử lý ở M02 | NT22, NT25 |
| B5 | T39: thu thiếu ở đơn giảm % đổi sang giảm VNĐ (dùng ở bước B2) | 4.10 quy tắc 8 |
| B6 | Rà giai đoạn bằng agent | |

## 3. Lệch so với tài liệu khi làm

Các điểm tự chốt theo đề xuất khi làm (người dùng cho phép 07/12/2026), cần người dùng xem lại. Không điểm nào đổi quy tắc tiền, nợ, quỹ, kho.

### Báo cáo, xuất file

| # | Chỗ | Đã làm | Vì sao |
|---|---|---|---|
| L1 | M15 | Dòng "Trực tiếp" không bấm vào được | Không có cấp con để mở; hàng hoá bán trực tiếp đã có ở M16 khi lọc thư mục cha |
| L2 | M02 | Tiêu đề "Tổng quan" chỉ cho trình đọc màn hình; mắt thấy tên tiệm | Wireframe M02 đầu trang là tên tiệm |
| L3 | M08 | Lọc "Còn nợ" gửi `filter=OWING` như M21 | Một tên cho một khái niệm (glossary) |
| L4 | M19 | Tên file công nợ, tồn kho: `CongNo_yyyy-MM-dd`, `TonKho_yyyy-MM-dd` (ngày xuất) | 10.1 chỉ có mẫu tên cho báo cáo theo kỳ; hai báo cáo này tính tại lúc xuất |
| L5 | M21, M23 | Thêm nút Xuất (chủ tiệm) | F43 cần chỗ mở M19 cho công nợ và tồn kho |
| L6 | File xuất | Thứ tự dòng theo máy chủ trả (mặc định của báo cáo), không theo cột đang sắp trên màn | Một file cho cả Excel và bản in; NT07 so số liệu, không so thứ tự |
| L7 | File xuất quỹ | Dòng ghi chú chuyển quỹ chỉ có khi kỳ đó có chuyển quỹ; có ghi chú "chưa có giá vốn" khi hiện lợi nhuận | Tránh dòng thừa |

### Bán khi mất mạng

| # | Chỗ | Đã làm | Vì sao |
|---|---|---|---|
| L8 | 4.10 quy tắc 5 | Giờ bán sau giờ máy chủ quá 1 phút mới coi là "ở tương lai" | Giờ bán đã chỉnh theo độ lệch nên còn sai số vài giây |
| L9 | 4.10 quy tắc 5 | Mọi lỗi nghiệp vụ khi ghi đơn ngoại tuyến đều vào Chờ xử lý, lý do là câu lỗi | Tiền đã thu; không được để đơn kẹt mãi trên điện thoại |
| L10 | 4.10 quy tắc 2 | Mã tạm dùng mã thiết bị máy chủ cấp (`T-TB000003-0001`), không phải dạng ngắn `A3` | Mã thiết bị đã có từ giai đoạn 1 |
| L11 | 9.3 `tien_thuc_giu` | Số thực giữ = số phải trả máy điện thoại tính | Khi mất mạng luôn thu đủ, không ghi nợ; tiền thối đã trừ |
| L12 | 4.10 quy tắc 8 | Phiếu thu khác cho phần dư: người tạo là chủ tiệm ghi đơn, giờ là giờ bán của hoá đơn | Phần dư thuộc cùng lần thu với hoá đơn |
| L13 | 4.10 quy tắc 6 | Ghi đơn vướng: chọn lại một hình thức (và tài khoản) cho cả số thực giữ, hoặc giữ như đơn gốc; chọn lại giờ bán | Đủ cho chỗ vướng là hình thức, tài khoản hay giờ; chọn lại từng khoản thì màn phức tạp |
| L14 | Mở app | Không tới được máy chủ khi mở app thì vào bằng người đăng nhập lần trước (lưu trên máy); có mạng lại máy chủ vẫn kiểm tra phiên | NT21 cần đóng, mở lại app khi máy chủ tắt |
| L15 | Bán khi mất mạng | Danh mục bán và hình thức thanh toán giữ bản sao trên máy (không có giá vốn, số dư); đăng xuất thì xoá | 4.10: bán bằng danh sách và giá đã tải |
| L16 | M06 | Máy báo mất mạng thì lưu chờ đồng bộ ngay, không chờ 15 giây; máy báo có mạng mà không tới máy chủ thì chờ 15 giây như 4.10 quy tắc 1 | Không bắt người bán chờ khi biết chắc không gửi được |
| L17 | Đồng bộ | Tự gửi khi mở app, khi có mạng lại và mỗi phút; mỗi lần đo lại giờ máy chủ | Quy tắc 3 cần giờ kết nối mới nhất; không dựa vào đồng bộ nền |
| L18 | M25 | Đơn ghi nợ chưa rõ kết quả nằm ở tab Trên máy này, ghi "Chờ xác nhận", tự gửi lại đúng thanh toán cũ. Máy chủ trả lỗi rõ ràng (không ghi) thì có nút "Bỏ khỏi máy" | M25 có "Chờ xác nhận"; đơn đã chắc không ghi thì giữ lại vô ích |
| L19 | Đăng xuất | Chỉ chặn khi còn đơn của chính người đó; đơn của người khác trên máy vẫn giữ sau khi đăng xuất | Đơn của người khác chờ người đó hoặc chủ tiệm gửi hộ |
| L20 | Dải ngoại tuyến | Có mạng mà còn đơn chờ vẫn hiện "N đơn chờ đồng bộ" | Máy chủ tắt nhưng Wi-Fi vẫn bắt: trình duyệt báo có mạng |
| L21 | M08 | Luôn có nút "Chờ đồng bộ (n)" | Ghi giấy bước 3 cần mở M25 để xem "Mọi đơn đã đồng bộ" |
| L22 | M06 | Máy chưa kết nối máy chủ lần nào thì chưa lưu được đơn ngoại tuyến, báo rõ | Chưa có mã thiết bị và độ lệch giờ |
| L23 | M25 | Tab Chờ xử lý chỉ liệt kê đơn đang chờ; đơn đã ghi, đã bỏ xem ở nhật ký | Chưa có yêu cầu xem lại đơn đã xử lý |

B5 (T39) làm luôn ở B2: `PendingOrderSettlement.DiscountWithShortfall`.
