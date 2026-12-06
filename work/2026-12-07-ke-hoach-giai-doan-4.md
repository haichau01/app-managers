# Kế hoạch: giai đoạn 4, báo cáo và bán khi mất mạng

Ngày: 07/12/2026. Trạng thái: **đang làm**.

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

(ghi khi làm)
