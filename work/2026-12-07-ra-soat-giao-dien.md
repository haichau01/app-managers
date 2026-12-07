# Rà soát giao diện toàn app và kế hoạch sửa

Ngày 07/12/2026. Người rà: đóng vai khách hàng khó tính kiêm người thiết kế giao diện.

## Cách rà

- Chụp ảnh thật trên bộ thử (`https://localhost:8443`, dữ liệu mẫu) bằng Playwright, ở 3 cỡ: điện thoại 360 px, điện thoại 360 px chữ 130%, máy tính 1.280 px. Hai vai trò: chủ tiệm và thu ngân. Khoảng 110 ảnh, gồm M01–M04, M06, M08, M09, M10–M16, M18, M20 (5 mục), M21, M23, M24, M25, trang Thêm, Tài khoản tôi, Đổi mật khẩu.
- Đối chiếu với mục 7 và mục 8 của tài liệu (mục 8 là `[ĐX]`, được đề xuất đổi).
- Chưa xem: M05 sửa dòng, M06 khi đơn có hàng, M07, M17, M19 trang in, M22, các bảng trượt (huỷ, giảm giá, khách), trạng thái mất mạng và lỗi, M10 hai khung. Ảnh chụp cả trang nên menu dưới và nút cố định nằm giữa ảnh; điểm nào nghi bị che đã ghi "cần thử trên máy thật".

## Nhận xét chung

App đã gọn, màu và bo góc thống nhất, chữ dễ đọc, số tiền căn phải, nợ đỏ, tiền vào xanh. Cài đặt (M20) và bộ chọn khoảng ngày trên máy tính đã đẹp.

Ba điểm làm app trông "chưa xong" nhất:

1. **Trên điện thoại, hàng nút lọc hay rớt dòng**: một nút lẻ nằm một mình ở dòng dưới (Tháng này, Đã huỷ, Tổng quỹ, Tồn ban đầu). Màn đầu tiên phải cuộn mới thấy dữ liệu.
2. **Trên máy tính, danh sách chỉ hiện 4–5 dòng một trang** vì bộ lọc và thẻ tổng chiếm nửa màn; dòng không có tiêu đề cột nên đọc như thẻ điện thoại kéo dài.
3. **Nhật ký (M20) hiện mã máy**: `CREATE_STOCK_DOCUMENT`, `lines: [{"quantity":10,...}]`, `fundId: 1`. Chủ tiệm không đọc được. Đây là lỗi thật, không chỉ là chuyện đẹp xấu.

## A. Lỗi chung, sửa một lần ở phần dùng chung

| # | Vấn đề | Thấy ở | Đề xuất |
|---|---|---|---|
| A1 | Nút lọc và tab rớt dòng ở 360 px, một nút nằm lẻ | M02 kỳ, M08 tab, M12 tab, M15 nút, M24 loại phiếu | Một hàng, chia đều bề rộng (kiểu nút gộp). Nhiều hơn 3 nút thì cuộn ngang, có mờ dần ở mép để biết còn nữa |
| A2 | Menu dưới không có biểu tượng; nhãn rớt 2–3 dòng: "Đơn / hàng", "Sổ / quỹ", "Tài / khoản / tôi" | Mọi màn trên điện thoại | Thêm biểu tượng trên nhãn; nhãn một dòng, chữ 12–13 px; "Tài khoản tôi" rút còn "Tài khoản" (8.7) |
| A3 | Nút **Xuất** đứng riêng một dòng, rộng bằng màn | M21, M23 (điện thoại), M12, M13 | Đặt cạnh bộ chọn thời gian hoặc ô tìm, cùng hàng, cỡ nút phụ nhỏ |
| A4 | Hai nhóm lọc cùng bắt đầu bằng "Tất cả", không có nhãn | M11 (thư mục + Đang bán), M23 (thư mục + Hết hoặc âm) | Nhóm thứ hai thành một nút bật tắt có tên rõ: "Chỉ hàng hết hoặc âm", hoặc ghi nhãn nhóm |
| A5 | Ô chọn kiểu gốc của trình duyệt (mũi tên khác, chiều cao khác) lẫn với ô chọn tự làm có ▾ | M08 Mọi hình thức, M12 loại giao dịch, M14 Quỹ, M24 Chọn hàng; M16 thì đã tự làm | Một kiểu ô chọn chung ở `shared/form`, cùng mũi tên, viền, cao 48 px |
| A6 | Tên bấm được gạch chân xanh trong thẻ, khác với "cả dòng bấm được" (8.4) | M10 tên thư mục, M15, M16 bảng báo cáo | Bỏ gạch chân, cả dòng bấm được, có › ở cuối. M10: chạm tên mở gì phải rõ, hiện vừa gạch chân vừa nút ⋯ |
| A7 | Ba chữ "chờ" khác nghĩa cạnh nhau: "1 đơn chờ xử lý" (M02), "Chờ đồng bộ (0)" (M08), "Đang chờ (2)" (M08 tab), "Đơn đang chờ" (M02) | M02, M08 | "Chờ đồng bộ" ẩn khi bằng 0 (vẫn mở được từ dải ngoại tuyến, M25). Khung "đơn chờ xử lý" ở M02 đổi sang kiểu cảnh báo vàng (8.1) với câu đủ ý: "1 đơn bán lúc mất mạng cần xử lý ›" |
| A8 | Trên máy tính trang thiếu tiêu đề, không đều: Tổng quan có "Rửa xe", Thư mục có tiêu đề, còn Đơn hàng, Sản phẩm, Tồn kho, Khách hàng, Sổ quỹ không có | Máy tính | Chọn một cách: hoặc mọi trang có tiêu đề nhỏ một dòng cùng hàng với ô tìm, hoặc mọi trang dựa vào menu ngang đang tô. Đề xuất cách thứ nhất, theo bố cục M08 "Tiêu đề, tìm kiếm" |
| A9 | Số âm dùng gạch nối "-2 can" thay vì "−" (8.5); số ra vào kho không có màu | M23 lịch sử nhập xuất | Dùng hàm định dạng chung có dấu "−", tô đỏ/xanh như sổ quỹ |
| A10 | Mã đứng trước tên: "SP000017 Nước hoa treo xe" | M23 | Tên trước, mã nhỏ màu phụ bên dưới như M11 |
| A11 | Nút cố định ở dưới (Tạo phiếu, Thêm khách, Lưu phiếu, Nhập hàng) có thể che dòng cuối | M12, M14, M21, M23, M24 | Cần thử trên máy thật: cuộn hết danh sách, dòng cuối và chữ "Trả tiền từ quỹ" ở M24 phải lộ hẳn trên nút |

## B. Máy tính: danh sách thành bảng

Hiện M08 chỉ 4 dòng một trang, M12 5 dòng, ở màn 800 px cao. Tài liệu M08 ghi "Máy tính: bảng có cột; bộ lọc bên trái"; code đang để bộ lọc ở trên.

| # | Màn | Đề xuất |
|---|---|---|
| B1 | M08 | Bộ lọc (thời gian, hình thức, Còn nợ) sang cột trái rộng ~260 px; tab và thẻ tổng gọn một dòng; bảng có cột Mã · Ngày giờ · Khách · Biển số · Hình thức · Còn nợ · Số tiền. Ô "Mọi hình thức" hiện kéo dài 900 px |
| B2 | M12 | Bảng cột riêng Ngày giờ, Nội dung, Mã phiếu, Người tạo, Quỹ, Số tiền. Cột Ghi chú trống thì ẩn. Bỏ tiêu đề gộp "Ngày giờ · Người tạo · Mã phiếu · Quỹ" |
| B3 | M11, M21, M23 | Tiêu đề cột. M23 thêm cột Giá vốn, Giá trị tồn căn phải |
| B4 | M15, M16 | Dòng cao 65 px quá thưa; hạ còn ~48 px. Cột số đứng sát nhau bên phải, không dàn hết bề rộng 1.280 px |

## C. Từng màn

| # | Màn | Vấn đề | Đề xuất |
|---|---|---|---|
| C1 | M01 | Nửa dưới trống; vừa biểu tượng mắt vừa chữ "Hiện" | Chỉ giữ biểu tượng mắt có nhãn đọc màn hình; đặt khối đăng nhập giữa màn, trên có biểu tượng app (`public/icon.svg`) |
| C2 | M02 | Máy tính: hai nút "Tạo đơn hàng" cạnh nhau, một cam một xanh | Xem câu hỏi Q1 |
| C3 | M03 | Thanh "0 sản phẩm · 0đ · Xem đơn" vẫn hiện khi đơn trống; trên máy tính trùng với khung Đơn mới bên phải | Ẩn khi đơn trống; ẩn trên máy tính vì đã có khung phải |
| C4 | M03 | Giá gốc ghi "(gốc 90.000đ)" và rớt dòng | Giá gốc gạch ngang, chữ phụ, cùng dòng hoặc dòng riêng không ngoặc |
| C5 | M03 | Chip thư mục bị cắt ở mép ("Nước", "Dịch") không có dấu hiệu cuộn | Mờ dần ở mép phải (như A1) |
| C6 | M03 máy tính | Khung Đơn mới bên phải phải đứng yên khi cuộn danh sách dài | Cần thử; nếu chưa thì `position: sticky` |
| C7 | M04 | Hai tiêu đề chồng nhau "Giỏ hàng" rồi "Đơn mới"; "Sửa" của khách là nút, "Sửa" của giảm giá là chữ gạch chân | Một tiêu đề; hai "Sửa" cùng kiểu nút nhỏ |
| C8 | M06 trống | Chỉ một câu "Đơn chưa có hàng..." không tiêu đề | Thêm tiêu đề Thanh toán và nút quay lại như các trang khác |
| C9 | M09 | Dải "Đã thanh toán · DH000045" làm khách nghĩ mã đơn khác mã hoá đơn | Ghi "Đã thanh toán · từ đơn DH000045" hoặc chỉ hiện ở phần Lịch sử. "Khách phải trả" rớt dòng ở M09 nhưng một dòng ở M04: dùng chung một khối |
| C10 | M12 điện thoại | Tên giao dịch "Thu bán hàng HD000046" rớt 2 dòng | Nội dung trên, mã hoá đơn sang dòng phụ cùng mã phiếu |
| C11 | M13 điện thoại | Nhóm "Tiền mặt" và tài khoản "Tiền mặt" bên trong lặp y hệt 4 con số | Nhóm chỉ có một tài khoản thì gộp làm một thẻ. Hai nút "Xem giao dịch", "Sửa số dư ban đầu" nằm cùng hàng |
| C12 | M15, M16 chữ 130% | Bảng tràn, cột DT thuần bị cắt; tên hàng rớt 3 dòng, dấu › đứng một mình | Điện thoại dùng thẻ thay bảng, hoặc cột tên co, số giữ một dòng. › đi liền chữ cuối |
| C13 | M15, M16 | Tên báo cáo nói 3 lần: tiêu đề, tab, đường dẫn "Báo cáo › Theo thư mục". Mũi tên ▸ mở thư mục con quá nhỏ để bấm | Điện thoại bỏ tiêu đề hoặc đường dẫn, giữ tab. Nút mở rộng ≥ 48 px |
| C14 | M18 | Mỗi lựa chọn lặp tên hai lần: "Hôm nay ✓ — Hôm nay 07/12/2026". "Hôm qua" có viền xanh như đang chọn (viền focus) nên trông có hai mục được chọn | Phần phụ chỉ ghi ngày: "07/12/2026", "01/12 – 07/12/2026". Viền focus chỉ hiện khi dùng bàn phím (`:focus-visible`) |
| C15 | M20 Nhật ký | Việc từ giai đoạn 2 trở đi hiện mã và JSON thô; trang máy tính dài hơn 11.000 px | Thêm chữ cho mọi việc và trường trong `auditLogLabels.ts` (và `.claude/glossary.md`); dòng hàng của phiếu tóm thành "3 dòng hàng, tổng 3.090.000đ"; trường mã nội bộ (`fundId`, `lines` thô) đổi thành tên quỹ hoặc ẩn |
| C16 | M20 máy tính | Đã có danh mục bên trái mà vẫn có "‹ Cài đặt" | Ẩn liên kết quay lại trên máy tính |
| C17 | M21 chi tiết | "Ngừng dùng", "Không cho nợ nữa" cùng kiểu nút thường cạnh "Sửa" | "Ngừng dùng" theo kiểu nút nguy hiểm (8.3: viền chữ đỏ, đặt xa), có hỏi xác nhận |
| C18 | Trang Thêm | Danh sách chữ xanh trơn, không biểu tượng, không ›; Đăng xuất giống mục khác. Khác hẳn trang Cài đặt và khung tài khoản trên máy tính | Dùng lại kiểu danh sách của Cài đặt (biểu tượng, ›); Đăng xuất đỏ, tách riêng như khung tài khoản máy tính. Áp dụng cả "Tài khoản tôi" của thu ngân |
| C19 | M25 | Không có nút quay lại; trạng thái trống chỉ một câu | Thêm "‹ Đơn hàng"; trạng thái trống có biểu tượng đã xong |

## D. Câu hỏi cho chủ tiệm

- **Q1.** Nút Tạo đơn: menu dưới và thanh trên màu cam (đã đổi ở F10), nút lớn ở M02 màu xanh. Cùng một việc hai màu. Chọn: (a) cùng cam ở mọi nơi, (b) cùng xanh theo 8.1. Trên máy tính có bỏ nút lớn ở M02 vì thanh trên đã có không? (Bố cục M02 có nút này, nên cần chủ tiệm đồng ý.)
- **Q2.** Menu "Sản phẩm" nhưng báo cáo ghi "Theo hàng hoá". Có đổi một chữ cho thống nhất không? (Tên M16 trong tài liệu là "hàng hoá".)
- **Q3.** Biểu tượng cho menu dưới (A2): đồng ý thêm không? Cần một bộ biểu tượng; trang Cài đặt đã có biểu tượng SVG tự vẽ, có thể dùng cùng cách, không thêm thư viện.

**Trả lời ngày 07/12/2026** (tài liệu 1.29): Q1 nút Tạo đơn màu cam ở mọi nơi, máy tính bỏ nút lớn ở M02. Q2 đổi "sản phẩm" thành "hàng hoá" trong tài liệu và giao diện. Q3 có biểu tượng cho menu dưới.

## E. Kế hoạch sửa

Mỗi đợt nhỏ, app vẫn chạy; mỗi việc một commit `💄` hoặc `🐛`, chụp lại ảnh 360 px, 130%, 1.280 px để so.

| Đợt | Việc | Lý do thứ tự |
|---|---|---|
| 1. Lỗi thật, nhỏ | C15 nhật ký; C14 bộ chọn thời gian; C3 thanh đơn trống; A7 ẩn Chờ đồng bộ (0); A9 dấu "−"; C9 dải mã DH | Sửa nhanh, người dùng thấy ngay, không đổi bố cục |
| 2. Phần dùng chung | A1 hàng nút một dòng; A5 ô chọn chung; A3 vị trí Xuất; A6 dòng bấm được; A4 nhóm lọc thứ hai; C18 trang Thêm | Sửa một chỗ, nhiều màn đẹp lên |
| 3. Menu dưới | A2 biểu tượng, nhãn một dòng | Chờ Q3 |
| 4. Bảng máy tính | B1 M08 bộ lọc trái; B2 M12; B3 M11, M21, M23; B4 M15, M16; A8 tiêu đề trang | Việc lớn nhất; làm M08 trước làm mẫu rồi áp cho màn khác |
| 5. Từng màn | C1, C4–C8, C10–C13, C16, C17, C19, A10 | Việc riêng lẻ, ít rủi ro |
| 6. Thử máy thật | A11, C6; các màn chưa xem (M05, M07, M17, M19, M22, bảng trượt, mất mạng) | Cần điện thoại thật hoặc dữ liệu đơn có hàng |
| Chờ trả lời | Q1, Q2 | Đụng bố cục M02 và tên trong tài liệu |

## F. Kết quả sửa (07–08/12/2026)

Mỗi việc một commit `💄` hoặc `🐛`. Đã chụp lại ảnh 360 px, 360 px chữ 130% và 1.280 px trên bộ thử sau mỗi đợt.

| Đợt | Đã làm |
|---|---|
| 1 | C15, C14, C3, A7, A9, C9 |
| 2 | A1, A5, A3, A4, A6, C18; Q1 nút Tạo đơn cam, máy tính bỏ nút lớn ở M02; Q2 đổi "sản phẩm" thành "hàng hoá" |
| 3 | A2 menu dưới có biểu tượng, nhãn "Tài khoản" |
| 4 | B1 M08 lọc bên trái, bảng có cột; B2 M12 mỗi phần một cột, cột Ghi chú chỉ có khi trang có phiếu huỷ hoặc chuyển quỹ; B3 tiêu đề cột M11, M21, M23 (lớp chung `list-columns-header`); B4 dòng báo cáo thấp, cột số 10rem |
| 5 | C1, C4, C5 (mờ dần ở mép mọi hàng chip cuộn ngang, chỉ khi còn cuộn được), C7, C8, C11, C13, C16, C17 (có hỏi lại), C19, A10 |
| 6 | A11: cuộn tới cuối M12, M23, M03 điện thoại, nút cố định không che thẻ cuối. C6: khung Đơn mới đứng yên khi cuộn trên máy tính |

Không sửa, kèm lý do:

- **A8** tiêu đề trang trên máy tính: không phải lỗi. Trang có trong menu ngang thì ẩn chữ tiêu đề vì menu đã tô đậm trang đang mở (trình đọc màn hình vẫn đọc); trang không có trong menu (Thư mục, chi tiết) thì giữ tiêu đề.
- **C10** M12 điện thoại: nội dung "Thu bán hàng HD000046" vẫn rớt 2 dòng. Chữ do máy chủ tạo sẵn; tách mã hoá đơn ở React phải đoán theo chữ, dễ sai. Muốn sửa thì máy chủ trả riêng mã hoá đơn trong danh sách giao dịch.
- **C12** báo cáo ở 360 px chữ 130%: bảng vẫn rộng hơn màn, cuộn ngang trong khung bảng (8.6), trang không vỡ; số giữ một dòng, › đi liền chữ cuối. Chưa đổi sang thẻ.

Còn phải thử trên điện thoại thật hoặc với dữ liệu riêng: M05, M07, M17, M19 trang in, M22, các bảng trượt, trạng thái mất mạng; mờ dần ở hàng chip trên Safari iPhone (Safari chưa hỗ trợ thì không có mờ, hàng vẫn cuộn được).
