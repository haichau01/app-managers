# Nhật ký quyết định

Các lần đổi thiết kế và lý do. Nội dung đang áp dụng nằm ở các mục được dẫn tới; nhật ký chỉ để biết **vì sao**. Số nhảy cóc là mã không còn dùng.

Đổi thiết kế thì sửa mục liên quan trước, rồi thêm một dòng vào đây với số tiếp theo.

## Quyết định chung và rửa xe

| # | Ngày | Quyết định | Vì sao | Ở đâu |
|---|---|---|---|---|
| T2 | 05/12/2026 | Chủ tiệm đầu tiên tạo bằng lệnh `init` trên máy chủ | Chưa có ai đăng nhập để tạo người dùng | Mục 16.6 |
| T3 | 04/12/2026 | `nhat_ky` thêm `nguon` (NGUOI_DUNG / ADMIN / HE_THONG); `nguoi_dung_id` chỉ bắt buộc khi NGUOI_DUNG | Lệnh admin trên máy chủ (tạo chủ tiệm đầu tiên, đặt lại mật khẩu) không có người dùng đăng nhập. Ghi rõ nguồn để nhật ký không có dòng "không biết ai làm" | Mục 9.3 |
| T4 | 05/12/2026 | Chỉ báo "đã bị khoá" khi mật khẩu đúng | Không để người lạ dò được tên đăng nhập có thật | M01 |
| T5 | 04/12/2026 | Công tắc theo dõi kho ẩn tới khi có màn nhập tồn ban đầu | Bật mà chưa nhập tồn thì kho âm | M11 |
| T6 | 05/12/2026 | Người khác đăng nhập trên cùng máy thì phiên cũ kết thúc, đơn trên máy vẫn giữ | Mỗi máy một phiên, không mất đơn | M01 |
| T7 | 06/12/2026 | Giá trong đơn trực tuyến khác giá hiện tại: không ghi nhật ký | Đơn lưu tạm vốn giữ giá lúc thêm hàng (B9) | Mục 4.3 |
| T9 | 04/12/2026 | Làm tròn số âm theo mục 16.2 | Hai mục có thể hiểu khác nhau | Mục 6.1, 16.2 |
| T11 | 04/12/2026 | Đơn ngoại tuyến bị trùng thì vào Chờ xử lý, không bị từ chối như đơn trực tuyến | Tiền đã thu thật | Mục 4.3, 4.10 |
| T12 | 04/12/2026 | Lệnh xoá dữ liệu thử bắt gõ tên cơ sở dữ liệu | Không xoá nhầm dữ liệu thật; chi tiết ở T52 | Mục 4.7 |
| T13 | 06/12/2026 | Gửi lại thanh toán sang hôm sau: trả đủ hoá đơn cho đúng người đã thu | Chi tiết ở T40 | Mục 2.2, 4.3 |
| T14 | 04/12/2026 | `phieu_thu_no` thêm `cach_tru` (CU_NHAT_TRUOC / MOT_HOA_DON) | Gửi lại phiếu thu nợ cùng mã (N31) cần biết người dùng đã chọn cách trừ nào. Nếu không lưu, máy chủ không phân biệt được "gửi lại" với "đổi sang trừ một hoá đơn" | Mục 9.3 |
| T15 | 05/12/2026 | Nhớt (lít) và Nước kính nạp sẵn với theo dõi tồn kho **tắt**; chủ tiệm bật và nhập tồn ban đầu khi có phần kho (giai đoạn 3) | Kho và màn nhập tồn M24 thuộc giai đoạn 3, công tắc theo dõi kho ẩn đến lúc đó (T5). Bật sẵn thì mỗi lần bán trừ kho thành âm và giá vốn bằng 0, báo cáo lợi nhuận sai | Mục 9.5 |
| T16 | 05/12/2026 | Phông chung là Be Vietnam Pro, đóng gói cùng app; chưa tải xong thì dùng phông có sẵn của thiết bị | Chủ dự án chọn phông này. Đóng gói cùng app để chạy được khi mất mạng và không phải mở CSP cho trang phông bên ngoài | Mục 8.2 |
| T17 | 05/12/2026 | Số tiền và số trong bảng dùng Be Vietnam Pro, căn phải; bỏ yêu cầu chữ số rộng bằng nhau | Be Vietnam Pro không có chữ số rộng bằng nhau (bật kiểu chữ số đều cũng không đổi). Chủ dự án chọn một phông cho cả app, chấp nhận cột số chỉ gần thẳng | Mục 8.2 |
| T18 | 05/12/2026 | Nút, ô nhập, thẻ và mục menu bo góc 12 px | Chủ dự án muốn giao diện mềm mại hơn | Mục 8.3 |
| T19 | 05/12/2026 | Tên đăng nhập không phân biệt hoa thường, lưu chữ thường | "Lan" và "lan" là một người | M20 |
| T20 | 05/12/2026 | Đổi mật khẩu, Đăng xuất nằm trong nút tài khoản ở góc phải | Menu ngang không đủ chỗ; chi tiết ở T27 | Mục 3.2 |
| T21 | 05/12/2026 | Một máy thử đăng nhập hoặc đổi mật khẩu quá 10 lần trong 15 phút thì tạm chặn máy đó | Người lạ trong Wi-Fi tiệm biết tên đăng nhập là khoá được chủ tiệm mãi, và gửi dồn làm máy chủ chậm | M01, mục 11.3. Thay bằng T36 ở 1.19 |
| T22 | 05/12/2026 | Đổi mật khẩu nhập sai mật khẩu hiện tại thì tính vào 5 lần sai | Người cầm máy đang đăng nhập không được thử mật khẩu mãi | Mục 11.3 |
| T23 | 05/12/2026 | Tên không có thật cũng đếm 5 lần sai rồi báo khoá tạm | Câu "Đã nhập sai 5 lần" không còn cho người lạ biết tên nào có thật (F01) | M01 |
| T24 | 05/12/2026 | Nút chính của form ngắn nằm ngay dưới ô cuối | Bàn phím dễ che nút cố định dưới, nhất là trên iPhone | Mục 8.3 |
| T25 | 05/12/2026 | Trước giai đoạn 4, dải mất mạng chỉ ghi "Đang ngoại tuyến. Kiểm tra kết nối mạng." | Chưa bán được khi mất mạng, câu "Đơn sẽ lưu trên máy này" sẽ hứa sai | Mục 7.0 |
| T26 | 05/12/2026 | Bảng `nguoi_dung`: `ten_hien_thi` thay bằng `ho_dem` (không bắt buộc) và `ten_rieng` (bắt buộc), mỗi trường tối đa 50 ký tự | Góc menu hiện tên ngắn "Lan", chỗ khác hiện họ tên đầy đủ để phân biệt người trùng tên | Mục 9.3, M20 |
| T27 | 05/12/2026 | Menu ngang của cả hai vai trò có nút tài khoản ở góc phải: hình tròn chữ cái đầu, tên, ▾; bấm mở họ tên, Đổi mật khẩu, Đăng xuất. Thu ngân trên máy tính không còn mục "Tài khoản tôi" | Menu ngang của chủ tiệm không có chỗ cho hai việc này; cùng một nút cho hai vai trò thì dễ nhận ra ai đang đăng nhập | Mục 3.2 |
| T28 | 05/12/2026 | Sửa người dùng chỉ đổi họ tên và vai trò; tên đăng nhập không đổi. Không hạ được chủ tiệm cuối cùng xuống thu ngân | Nhật ký và người dùng nhớ theo tên đăng nhập. Hạ chủ tiệm cuối cùng thì không ai vào được Cài đặt, giống khoá chủ tiệm cuối cùng | M20 |
| T29 | 05/12/2026 | Chủ tiệm không tự khoá, tự đổi vai trò, tự đặt lại mật khẩu của mình ở M20 | Tránh tự đăng xuất hay mất quyền vì bấm nhầm; đổi mật khẩu của mình đã có Đổi mật khẩu (hỏi mật khẩu hiện tại) | M20 |
| T30 | 05/12/2026 | Đặt lại mật khẩu: chủ tiệm gõ mật khẩu mới hai lần; mọi phiên của người đó kết thúc | Giống lệnh `reset-password` trên máy chủ; gõ hai lần để không đặt nhầm | M20 |
| T31 | 05/12/2026 | Nhật ký mới nhất trước, lọc theo khoảng ngày và người | Tìm nhanh ai đã làm gì trong một ngày | M20 |
| T32 | 05/12/2026 | Sắp xếp danh mục bằng Lên trên, Xuống dưới trong menu ⋯, thay cho kéo ☰ | Kéo trên điện thoại dễ nhầm với cuộn; người dùng trình đọc màn hình không kéo được; không cần thêm thư viện | M10 |
| T33 | 05/12/2026 | Ẩn danh mục cha thì con không hiện ở M03, nhưng mỗi con giữ trạng thái ẩn riêng; hiện lại cha thì con trở về như trước | Hiện lại cha không phải hiện từng con bằng tay, và con đã tự ẩn trước đó vẫn ẩn | M10 |
| T34 | 05/12/2026 | Bật **Nhập giá khi bán** thì giảm giá mặc định bị xoá khi lưu | Giảm giá ẩn mà vẫn áp dụng thì người bán không biết vì sao giá bị giảm | Mục 5.2 |
| T35 | 05/12/2026 | Công tắc **Theo dõi tồn kho** ở M11 chỉ hiện từ giai đoạn 3 | Bật công tắc phải mở M24 nhập tồn ban đầu, mà M24 làm ở giai đoạn 3 | M11 |
| T36 | 06/12/2026 | Thay T21: chặn theo địa chỉ cùng tên đăng nhập (10 lần trong 15 phút); mọi tên từ một địa chỉ cộng lại quá 60 lần thì chặn cả địa chỉ | Máy chủ có thể thấy mọi điện thoại chung một địa chỉ; chỉ chia theo địa chỉ thì một người chặn được việc đăng nhập của cả tiệm | Mục 11.3, M01 |
| T37 | 06/12/2026 | Giá vốn từ 0, tối đa 4 số lẻ, dấu chấm ngăn nghìn, dấu phẩy là số lẻ | Gõ "185.000" từng bị hiểu là 185đ, lợi nhuận sai nghìn lần | Mục 5.2 |
| T38 | 06/12/2026 | Giảm giá mặc định 0đ hoặc 0% coi như không giảm | Dòng đơn không hiện "Giảm 0đ" vô nghĩa | Mục 5.2 |
| T39 | 06/12/2026 | Thu thiếu ở đơn giảm cả đơn theo %: đổi sang giảm VNĐ, cộng thêm phần thiếu | Giữ % thì số tiền giảm không còn bằng làm tròn(tổng × %), khó kiểm tra | Mục 4.10, quy tắc 8 |
| T40 | 06/12/2026 | Thu ngân gửi lại lần thanh toán sang ngày sau vẫn nhận đủ hoá đơn, nếu chính người đó đã thu | Mạng chậm qua 0 giờ: mục 4.3 trả hoá đơn cũ, nhưng 2.2 không cho thu ngân xem hoá đơn ngày khác. Người bán phải thấy đơn đã thu để không thu tiền lần nữa | Mục 2.2, 4.3 bước 2 |
| T41 | 06/12/2026 | Xuất file báo cáo quỹ (F29) và công nợ (F43) làm ở giai đoạn 4, cùng xuất báo cáo bán hàng. Giai đoạn 3 vẫn có đủ số trên màn hình | Chọn thư viện Excel, PDF và làm màn M19 một lần cho mọi báo cáo | Mục 13.1 |
| T42 | 06/12/2026 | Số dư ban đầu và số tiền phiếu thu, chi, chuyển quỹ tối đa 999.999.999.999đ (số dư ban đầu tính cả chiều âm) | Số lớn hơn thì app trên điện thoại có thể đọc sai | M13, M14 |
| T43 | 06/12/2026 | Không tạo phiếu thu, chi, chuyển quỹ vào quỹ đã ngừng dùng. Phiếu đã ghi vẫn huỷ được | Tài khoản ngừng dùng không còn nhận hay trả tiền | M14 |
| T44 | 06/12/2026 | Khách đã ngừng dùng thì không ghi nợ được, kể cả chủ tiệm | Khách ngừng dùng không còn hiện để chọn; nợ mới phải thuộc khách đang theo dõi | Mục 4.8 |
| T45 | 06/12/2026 | Đã trả đủ mà vẫn bật Ghi nợ: máy chủ từ chối | Không gắn khách nợ vào hoá đơn không có nợ | M06 |
| T46 | 06/12/2026 | Tên, số điện thoại, biển số trên hoá đơn giữ như người bán nhập; không tự chép từ khách nợ | Hoá đơn ghi đúng điều người bán thấy lúc bán | Mục 4.8 |
| T47 | 06/12/2026 | Huỷ hoá đơn hay phiếu nhập ghi trước lần bật theo dõi kho gần nhất: không đổi kho. Ví dụ: tồn 10, bán 2, kiểm kho về 0, tắt, bật, tồn ban đầu 5, huỷ hoá đơn cũ thì tồn vẫn 5 | Tồn ban đầu là số đếm thực tế; cộng, trừ biến động của lần theo dõi trước làm tồn sai so với kệ | Mục 6.6 quy tắc 4, 7 |
| T48 | 06/12/2026 | Huỷ phiếu nhập khi hàng đang tắt theo dõi: không đổi kho, vẫn huỷ phiếu chi đi kèm | Giống huỷ hoá đơn khi tắt theo dõi (quy tắc 4) | Mục 6.6 quy tắc 7 |
| T49 | 06/12/2026 | Máy tính: danh sách dài (M08, M11, M12, M17, M21, M23, lịch sử nhập xuất) mỗi trang vừa một màn, không cuộn, thay cho 50 dòng mỗi trang; thanh chuyển trang có Đầu, Trước, ô gõ số trang, Sau, Cuối. M08, M12 thay tiêu đề ngày bằng cột ngày giờ. Điện thoại và nhật ký M20 giữ Xem thêm | Chủ tiệm muốn thấy cả trang và thanh chuyển trang cùng lúc, không phải cuộn; gõ số trang nhanh hơn khi có nhiều trang | Mục 8.4, M08, M17 |
| T50 | 07/12/2026 | M19 có hai nút: **Tải Excel** và **In hoặc lưu PDF**. PDF lưu bằng "Lưu thành PDF" trong hộp thoại in, từ bản in khổ A4 của app; số trang do trình duyệt in | Thư viện PDF miễn phí cho thương mại không còn: PDFsharp/MigraDoc từ bản 6.5 là AGPL, QuestPDF chỉ miễn phí khi doanh thu dưới mức, iText là AGPL. Bản in còn dùng chung cho nút In | M19, mục 10.1, 16.1 |
| T51 | 07/12/2026 | Đơn ngoại tuyến có giờ bán trước lần xoá dữ liệu thử gần nhất là đơn **bị vướng**, vào Chờ xử lý để chủ tiệm bỏ | Phiên kết thúc mà không tự đăng xuất (người khác đăng nhập trên máy, bị khoá, đổi mật khẩu, bỏ không 30 ngày) thì máy vẫn giữ đơn bán thử. Gửi lên sau khi xoá, đơn sẽ thành hoá đơn thật | Mục 4.7 bước 5, 4.10 quy tắc 5 |
| T52 | 07/12/2026 | Lệnh xoá dữ liệu thử vẫn chạy lại được, nhưng in tên tiệm, tên cơ sở dữ liệu, số hoá đơn sẽ xoá và bắt gõ lại tên cơ sở dữ liệu | Lệnh ở bộ thử và bộ thật giống hệt nhau, gõ nhầm danh mục là xoá dữ liệu thật | Mục 4.7 bước 5 |
| T53 | 11/12/2026 | Module phòng trọ: nhiều khu, mỗi khu sổ quỹ và báo cáo riêng; tách rời hoàn toàn với rửa xe, bảng riêng | Chủ tiệm quản lý thêm nhà trọ; muốn tách ra được sau này | Mục 1.8, 17 |
| T54 | 11/12/2026 | Vai trò **Cấp cao nhất** (đúng một) và **Quản lý khu** (một khu) | Mỗi khu có người quản lý riêng; một người quản trị toàn bộ | Mục 2.1, 17.2 |
| T55 | 11/12/2026 | Chủ tiệm chỉ quản lý tài khoản rửa xe và chỉ tạo được thu ngân; không vào phòng trọ trừ khi được giao khu | Chỉ cấp cao nhất tạo mọi tài khoản và giao khu | Mục 2.2, M20 |
| T56 | 11/12/2026 | Rửa xe và phòng trọ có hai trang quản trị riêng (M20, PM14); nhật ký phòng trọ lưu riêng | Hai module tách rời; chủ tiệm rửa xe không thấy dữ liệu phòng trọ | M20, mục 17.2, 17.7 |
| T57 | 12/12/2026 | Quyền vào phòng trọ dựa vào việc giao khu; chủ tiệm được giao một khu thì thấy cả hai module. Bỏ giao khu của chủ tiệm không đăng xuất | Chủ tiệm có thể quản lý thêm một khu; không làm gián đoạn bán rửa xe | Mục 2.1, 17.2, PNT09 |
| T58 | 12/12/2026 | Mã ngắn khu chỉ đặt lúc tạo; bảo trì chỉ ảnh hưởng khu đó; chuyển quỹ giữa hai khu ghi hai phiếu theo mã từng khu | Giữ dãy số phiếu liền mạch theo khu | Mục 17.2, 17.9 |
| T59 | 12/12/2026 | Phí và nước theo người không chia ngày; chỉ số tính theo hợp đồng, bắt đầu từ lần chốt lúc nhận phòng; hoá đơn huỷ không chặn tạo lại; thêm Huỷ trả phòng | Chủ dự án chốt; có cách sửa khi nhập sai lúc trả phòng | Mục 17.5, 17.9 |
| T60 | 12/12/2026 | PM04, PM15 là một phần của PM16 | Gom trang quản trị khu | Mục 17.7 |
| T61 | 12/12/2026 | Phòng thêm "Tầng hoặc dãy", khách thuê thêm "Ngày sinh", hợp đồng thêm "Số người" | Bản thiết kế PM05, PM06, PM07 có ba ô này | Mục 17.9 |
| T62 | 12/12/2026 | Giao diện gọi là "Nhà trọ", không dùng chữ "Khu" | Chủ dự án yêu cầu | Mục 17.1, 17.2 |
| T63 | 12/12/2026 | Tiền phòng trọ và tiền rửa xe không liên quan nhau; bỏ câu gợi ý ghi phiếu tay ở hai bên; không có loại phiếu "Chi khác" | Chủ dự án chốt: phiếu chi của phòng trọ chỉ là chi phí của phòng trọ | Mục 17.1, 17.5 |
| T64 | 12/12/2026 | Hoá đơn đã thu một phần vẫn sửa được khoản cộng, trừ; tổng không thấp hơn số đã thu | Tài liệu chưa nói rõ; chủ dự án chốt | Mục 17.5 |
| T65 | 13/12/2026 | Chỉ cấp cao nhất đặt lại mật khẩu của chủ tiệm và đổi vai trò chủ tiệm, thu ngân. Chủ tiệm vẫn sửa họ tên, khoá, mở khoá; đặt lại mật khẩu cho thu ngân | Chủ tiệm này có thể đăng nhập bằng tài khoản chủ tiệm kia và xem phòng trọ được giao cho người đó. Hạ vai trò rồi đặt lại mật khẩu cũng ra cùng kết quả, nên phải chặn cả hai | Mục 2.2, M20 |
| T66 | 13/12/2026 | Khách đã trả phòng thì không huỷ hoá đơn; muốn huỷ thì huỷ trả phòng trước | Huỷ xong mất khoản nợ mà không tạo lại hoá đơn được | Mục 17.5 quy tắc 15 |
| T67 | 13/12/2026 | Lúc tạo hợp đồng nhận được một phần tiền cọc | Khách đưa trước một phần | Mục 17.5 quy tắc 16, PM07 |
| T68 | 13/12/2026 | Thu tiền phòng, nhận cọc ghi lùi ngày được | Nhận tiền hôm trước, hôm sau mới ghi | Mục 17.5 quy tắc 14, 16 |
| T69 | 13/12/2026 | "Còn nợ" ở Tổng quan và danh sách phòng chỉ tính khách đang thuê | Hai chỗ phải khớp nhau | Mục 17.5 quy tắc 12, PM01 |
| T70 | 13/12/2026 | Trả phòng trong tháng đã có hoá đơn: hoá đơn cuối thay hoá đơn tháng, giữ phần đã thu, trả lại phần dư bằng phiếu Trả lại tiền phòng | Trước đây phải huỷ phiếu thu và hoá đơn bằng tay | Mục 17.3, 17.5 quy tắc 17a, 21, 22, 25, 26, ví dụ 3a |
| T71 | 13/12/2026 | Xoá được hợp đồng tạo nhầm, tự huỷ phiếu nhận cọc, phải gõ lại số phòng và ghi lý do | Trước đây không có cách sửa khi chọn nhầm phòng, nhầm khách | Mục 17.5 quy tắc 23a–23c |
| T72 | 13/12/2026 | Chia sẻ hoá đơn bằng ảnh như hoá đơn giấy, vẫn giữ cách gửi chữ | Khách quen nhận ảnh; chữ để chép số tài khoản | PF16 |
| T73 | 13/12/2026 | Ghi khoá cả khu thay cho khoá hợp đồng, hoá đơn, quỹ | Khớp code đang chạy: ít trường hợp sai hơn, mỗi khu chỉ một, hai người ghi | Mục 17.9 |
| T74 | 19/12/2026 | Đơn ngoại tuyến có giờ bán trước ngày bắt đầu của quỹ nhận tiền là đơn **bị vướng**, vào Chờ xử lý | Tiền đó đã đếm trong số dư ban đầu; ghi thẳng thì số dư quỹ cộng hai lần | Mục 4.10 quy tắc 5, 6; mục 12 dòng 45 |
| T75 | 19/12/2026 | Ở Tổng quan, bấm đơn đang chờ mở trang chi tiết đơn M09, không mở thẳng M04 | Giữ như app đang chạy | M02 |
| T76 | 19/12/2026 | Cấp cao nhất tải dữ liệu thành file mã hoá, **chọn cả hai, chỉ rửa xe hoặc chỉ nhà trọ**, mỗi tuần hoặc bất kỳ lúc nào | Có bản sao trong tay khi máy chủ và nơi sao lưu cùng hỏng. Là lớp phụ, không thay sao lưu tự động. Tách được từng phần để nạp phần này không đụng phần kia | Mục 4.11, 11.4, M26 |
| T77 | 19/12/2026 | Nút nạp trong app: so thời gian với dữ liệu đang có, chỉ thêm và cập nhật khi file mới hơn và chứa đủ dữ liệu đang có; rẽ nhánh thì không tự gộp | Gộp hai nhánh sẽ trùng mã, sai quỹ, công nợ, kho | Mục 4.11, trường hợp 46 |
| T78 | 19/12/2026 | Máy chủ trống nạp bằng lệnh `import-backup`; file chỉ nạp vào đúng phiên bản cấu trúc dữ liệu đã tạo ra nó | Tài khoản tạo trước sẽ trùng số với dữ liệu trong file; nạp khác phiên bản có thể sai dữ liệu | Mục 4.11, 16.6, trường hợp 47 |
| T79 | 19/12/2026 | Nạp bằng tài khoản ít quyền của app | Không để mật khẩu toàn quyền trong app đang chạy | Mục 16.5 |
| T80 | 19/12/2026 | Tài khoản dùng chung nên có trong cả hai phần; khi nạp thì thêm tài khoản thiếu, giữ bản sửa mới hơn, không xoá | Mỗi phần phải tự nạp được vào máy chủ trống | Mục 4.11 |
| T81 | 20/12/2026 | Mọi nhật ký chỉ cấp cao nhất xem được; chủ tiệm và quản lý khu không còn mục Nhật ký | Chủ dự án yêu cầu | Mục 2.2, 11.5, 17.2, M20, PM15, PM16 |
| T82 | 20/12/2026 | Lần tải, nạp bản sao lưu ghi ở nhật ký chung, kể cả phần nhà trọ | Nhật ký phòng trọ phải gắn với một khu | Mục 11.5 |
| T83 | 26/12/2026 | Thêm vai trò **Quản trị** có mọi quyền như cấp cao nhất, tạo được trong app | Chủ dự án cần người khác quản lý cả rửa xe lẫn nhà trọ mà không dùng chung tài khoản cấp cao nhất | Mục 2.1, 17.2 |
| T84 | 26/12/2026 | Tiệm chưa có hình thức thanh toán nào thì app tự thêm Tiền mặt, Chuyển khoản và tài khoản "Ngân hàng" | Màn thanh toán báo chưa có hình thức nào, không bán được | Mục 9.5 |
| T85 | 26/12/2026 | Nhân đôi đơn và hàng hoá; xem trước hoá đơn. Đơn nhân đôi lấy giá hiện tại, bỏ hàng đã ngừng bán | Chủ dự án yêu cầu | M06, M09, M11 |
| T86 | 27/12/2026 | Phiếu chi tay chọn loại chi, chủ tiệm tự thêm loại (F52); báo cáo khoản chi theo loại, xuất Excel (F53, M27). Hàng để bán ghi bằng phiếu nhập, báo cáo tự chia theo danh mục; đồ dùng trong tiệm ghi bằng phiếu chi | Chủ tiệm muốn biết mỗi tháng tiền điện, đi chợ, nhập nước hoa, nhập nhớt là bao nhiêu; lý do gõ tự do thì không cộng được. Một lần mua ghi cả hai nơi sẽ bị tính hai lần | Mục 6.1 quy tắc 22, 9.3, 9.5, 10.7, M14, M15, M20, M27 |
| T87 | 02/01/2027 | Hàng hoá chưa có lịch sử thì xoá hẳn, đã có thì cấp cao nhất và Quản trị xoá mềm | Chủ dự án yêu cầu; hoá đơn, báo cáo cũ phải giữ nguyên | F06, mục 2.2, M11 |
| T88 | 02/01/2027 | Trang hàng hoá, danh mục, phòng, cài đặt nhà trọ: mọi nút chung một hàng ở đầu trang, kể cả Cho thuê, Thu tiền và nút xoá (trước đây ở cuối) | Chủ dự án yêu cầu, cho dễ thấy và dễ bấm | Mục 8.3 |
| T89 | 02/01/2027 | Cấp cao nhất và Quản trị xoá được hoá đơn vào Thùng rác, khôi phục trong 30 ngày; trừ mọi phiếu quỹ, doanh thu, nợ ở ngày cũ và cộng lại kho. Quá hạn vẫn giữ dữ liệu ở máy chủ. Thay quy tắc "hoá đơn không xoá được" | Chủ dự án yêu cầu; giữ dữ liệu để đơn gửi lại không thành hoá đơn mới và bản sao lưu vẫn so được | F54, mục 2.2, 4.4, 4.11, 6.1 quy tắc 23, 6.7, M09, M28 |
| T90 | 02/01/2027 | Xoá được mọi phần nhập tay, đều vào Thùng rác 30 ngày rồi **xoá hẳn khỏi cơ sở dữ liệu**. Phần riêng mất cả dữ liệu đi cùng, phần dùng chung chỉ mất chính nó. Có bảng ảnh hưởng trước khi xoá, khôi phục. Thay T87 và phần "quá hạn vẫn giữ dữ liệu" của T89 | Chủ dự án yêu cầu, đã biết báo cáo cũ sẽ giảm khi xoá phần riêng | F04, F06, F27, F52, F54, mục 2.2, 4.11, 4.12, 9.3, M28 |
| N31 | 04/12/2026 | Gửi lại phiếu thu nợ, phiếu kho, phiếu quỹ với **cùng mã chống trùng nhưng khác nội dung**: từ chối, cho xem phiếu đã ghi | Phiếu bị treo, người dùng sửa số tiền rồi gửi lại. Nếu máy chủ trả phiếu cũ, người dùng tưởng đã ghi số mới | Mục 16.2, NT19, trường hợp 42 |
| N32 | 04/12/2026 | Gửi lại Lưu tạm: giống hệt thì thành công; khác nội dung thì xét như một lần sửa, theo phiên bản | Mã chống trùng của đơn giữ suốt đời đơn. Nếu coi mọi lần gửi trùng mã là gửi lại thì lần sửa sau bị mất | Mục 4.3 |
| N33 | 04/12/2026 | Hai máy cùng huỷ một phiếu: chỉ huỷ một lần, máy sau thấy trạng thái mới | Huỷ phiếu nhập hai lần sẽ trừ kho hai lần; huỷ phiếu thu nợ cùng lúc huỷ hoá đơn có thể hoàn tiền sai | Mục 16.2, trường hợp 43 |
| N34 | 04/12/2026 | Hai chủ tiệm khoá nhau cùng lúc: máy chủ xét lần lượt, luôn còn ít nhất một chủ tiệm | Mục 2.1 có quy tắc nhưng chưa nói khi làm cùng lúc; nếu kiểm tra song song thì cả hai cùng bị khoá | Mục 2.1, trường hợp 44 |

## Quyết định về phòng trọ

Trong chú thích code của phòng trọ, "D2", "D20"... là các dòng dưới đây.

| # | Ngày | Quyết định |
|---|---|---|
| D1 | 11/12/2026 | Mỗi khu trọ một quỹ riêng |
| D2 | 11/12/2026 | Rửa xe và phòng trọ **chung một cơ sở dữ liệu, nhưng bảng riêng**. Hai module **tách rời hoàn toàn**, để sau này tách ra app hoặc cơ sở dữ liệu riêng được |
| D3 | 11/12/2026 | Không chuyển tiền giữa quỹ phòng trọ và quỹ rửa xe trong app |
| D4 | 11/12/2026 | Quyền theo module: người vào được rửa xe chưa chắc vào được phòng trọ, và ngược lại |
| D5 | 11/12/2026 | Mỗi tài khoản quản lý khu chỉ quản lý **đúng một khu**. Có tài khoản **cấp cao nhất** toàn quyền cả phòng trọ và rửa xe |
| D6 | 11/12/2026 | Quản lý khu **toàn quyền trong khu của mình**, chỉ thấy khu của mình |
| D7 | 11/12/2026 | **Đúng một** tài khoản cấp cao nhất. Rửa xe có quản trị riêng của rửa xe |
| D8 | 11/12/2026 | Chỉ tài khoản cấp cao nhất tạo tài khoản và phân quyền; dùng cả khi cần bảo trì một khu |
| D9 | 11/12/2026 | Thu ngân làm hai việc vẫn dùng hai tài khoản |
| D10 | 11/12/2026 | Chưa làm bật tắt từng quyền nhỏ; bảo trì bằng khoá tài khoản và chế độ bảo trì khu |
| D11 | 11/12/2026 | Cấp cao nhất tạo được **mọi** tài khoản. Chủ tiệm rửa xe chỉ tạo được tài khoản **của tiệm** (thu ngân) |
| D12 | 11/12/2026 | Ở tiệm có một tài khoản chủ tiệm. Tài khoản này là **cấp cao nhất ở tiệm rửa xe**, có quyền tạo tài khoản cho tiệm. Tài khoản cấp cao nhất toàn hệ thống (`SuperAdmin`) là tài khoản **khác**, tạo mới |
| D13 | 11/12/2026 | Làm phòng trọ ngay, song song giai đoạn 5 rửa xe |
| D14 | 11/12/2026 | Ít nhất 2 khu, mỗi khu khoảng 10 phòng; thêm phòng bất kỳ lúc nào |
| D15 | 11/12/2026 | Lưu số CCCD **và ảnh CCCD** (mục 17.8) |
| D16 | 11/12/2026 | Không làm khi mất mạng |
| D17 | 11/12/2026 | Mỗi khu tài khoản ngân hàng riêng |
| D18 | 11/12/2026 | Cách tính nước, lẻ ngày, kỳ hoá đơn, trừ cọc theo mục 17.5, chỉnh được sau |
| D19 | 11/12/2026 | Rửa xe và phòng trọ có **hai trang quản trị riêng** |
| D20 | 11/12/2026 | Nhật ký phòng trọ ở bảng riêng `rental.audit_logs`, xem ở trang quản trị phòng trọ |
| D21 | 12/12/2026 | Tài khoản **tiệm** không thấy gì của phòng trọ, tài khoản **trọ** không thấy gì của rửa xe. Ngoại lệ: tài khoản **chủ tiệm** được cấp cao nhất giao thêm một khu thì thấy cả hai: rửa xe đầy đủ, phòng trọ **chỉ khu của mình** với quyền như quản lý khu |
| D22 | 12/12/2026 | Quyền vào phòng trọ dựa vào dòng giao khu (`property_managers`), không dựa vào vai trò |
| D23 | 12/12/2026 | Bỏ giao khu của chủ tiệm: chỉ mất quyền phòng trọ, không đăng xuất (không làm gián đoạn bán rửa xe) |
| D24 | 12/12/2026 | Mã ngắn khu đặt lúc tạo khu, không đổi được |
| D25 | 12/12/2026 | Chuyển quỹ giữa hai khu: mỗi khu một phiếu theo mã khu đó. Bảo trì chỉ ảnh hưởng khu đang bảo trì. Quỹ phòng trọ và quỹ rửa xe không liên quan nhau |
| D26 | 12/12/2026 | Huỷ trả phòng theo đề xuất (tài liệu 17.5, quy tắc 20–23), chỉnh được sau |
| D27 | 12/12/2026 | Hoá đơn đã huỷ không chặn tạo lại hoá đơn cùng kỳ |
| D28 | 12/12/2026 | Phí và nước theo người không chia ngày, chỉnh bằng khoản cộng, trừ. Chỉ số của hợp đồng bắt đầu từ lần chốt lúc nhận phòng |
| D29 | 12/12/2026 | Không thêm loại phiếu "Chi khác": mọi phiếu chi ghi tay là Chi phí |
| D30 | 12/12/2026 | Tiền phòng trọ và tiền rửa xe không được liên quan nhau, kể cả ghi phiếu tay hai bên (siết D3) |
| D31 | 12/12/2026 | Giao diện dùng chữ "Nhà trọ", bỏ chữ "Khu". Bản thiết kế HTML và tài liệu vẫn viết "khu" |
| D32 | 12/12/2026 | Hoá đơn đã thu một phần vẫn sửa được khoản cộng, trừ, tổng không thấp hơn số đã thu |
| D33 | 13/12/2026 | Chỉ cấp cao nhất đặt lại mật khẩu của chủ tiệm và đổi vai trò |
| D34 | 13/12/2026 | Khách đã trả phòng thì không huỷ hoá đơn |
| D35 | 13/12/2026 | Tạo hợp đồng nhận được một phần tiền cọc |
| D36 | 13/12/2026 | Thu tiền phòng, nhận cọc ghi lùi ngày được |
| D37 | 13/12/2026 | "Còn nợ" ở Tổng quan và danh sách phòng chỉ tính khách đang thuê |
| D38 | 13/12/2026 | Trả phòng trong tháng đã có hoá đơn: tính lại hoá đơn, trả lại khách phần thu dư bằng phiếu Trả lại tiền phòng |
| D39 | 13/12/2026 | Xoá được hợp đồng tạo nhầm: tự huỷ phiếu nhận cọc, chặn khi còn hoá đơn, xác nhận kỹ |
| D40 | 13/12/2026 | Chia sẻ hoá đơn bằng ảnh như hoá đơn giấy; vẫn gửi được bằng chữ |
| D41 | 13/12/2026 | Khoá cả khu khi ghi (theo code); nút Huỷ hoá đơn viền đỏ, đặt cuối trang (theo 8.3, khác bản vẽ) |
| D42 | 26/12/2026 | Tiền phòng luôn đủ một tháng, kể cả vào hay ra giữa tháng (thay phần lẻ ngày của D18). Người dùng thử thấy hoá đơn chia ngày là sai với cách tiệm đang thu |
| D43 | 26/12/2026 | Cho thuê làm trên một màn: gõ thẳng tên khách, cọc nằm cùng phòng; bỏ ô ngày hết hạn. Hồ sơ khách và hợp đồng vẫn có ở phía sau để giữ lịch sử, cọc, trả phòng |
| D44 | 26/12/2026 | Khu mới mặc định nước khoán 100.000đ mỗi phòng; khu đang có giữ nguyên |
| D45 | 26/12/2026 | Xoá được phòng chưa từng cho thuê; đã có hợp đồng thì không, để không mất lịch sử |
| D46 | 26/12/2026 | Bỏ hẳn ngày hết hạn hợp đồng trên giao diện, kể cả hợp đồng cũ: trang phòng, form sửa, danh sách phòng, nhắc việc. Ngày đã ghi vẫn nằm ở máy chủ, sửa hợp đồng thì được xoá |
| D47 | 02/01/2027 | Thay D45: phòng đã từng cho thuê thì cấp cao nhất xoá mềm được; xoá nhà trọ trống thì xoá hẳn, đã có dữ liệu thì xoá mềm và không đổi dữ liệu nào khác (PF24, PF25) |
| D48 | 02/01/2027 | Thay phần nhà trọ của D47: xoá nhà trọ là xoá hẳn cùng mọi số liệu, không chặn khi còn người thuê, nợ, cọc, tiền quỹ; nhà trọ đã xoá mềm trước đây cũng xoá hẳn khi cập nhật app. Người dùng yêu cầu, đã biết báo cáo cũ mất số và không khôi phục được (PF25) |
| D49 | 02/01/2027 | Thay cách xoá ở D48: nhà trọ vào Thùng rác 30 ngày, khôi phục được, rồi mới xoá hẳn; phòng đã xoá mềm cũng khôi phục được, không thời hạn vì hoá đơn cũ vẫn cần phòng. Người dùng yêu cầu lấy lại được khi xoá nhầm (PF24, PF25) |
| D50 | 02/01/2027 | Xoá hoá đơn phòng vào Thùng rác cùng phiếu thu của nó, khôi phục trong 30 ngày, như T89. Chặn khi phiếu thu trả chung nhiều hoá đơn hoặc khách đã trả phòng. Chủ dự án yêu cầu (PF26) |
| D51 | 02/01/2027 | Nhà trọ theo T90: phòng, khách thuê, phiếu, tài khoản ngân hàng, phí dịch vụ cũng xoá được. Phòng mất theo hợp đồng, hoá đơn, phiếu, không chặn khi còn người thuê, nợ, cọc; phòng đã xoá trước đây cũng vậy, hạn 30 ngày tính từ lúc đã xoá. Thay phần phòng của D47, D49. Chủ dự án yêu cầu (PF24, PF26) |
| D52 | 03/01/2027 | Bỏ chuyển tiền giữa các khu (thay phần đó của D25, T58): các khu hoàn toàn không liên quan nhau. Phiếu cũ giữ nguyên số tiền, cắt liên kết. Chủ dự án yêu cầu từ đầu; chức năng này do bên làm đề xuất rồi ghi nhầm là yêu cầu (R-Q2, PF22) |

## Thay đổi về giao diện và cách gọi

| Ngày | Thay đổi |
|---|---|
| 27/12/2026 | Máy tính, theo yêu cầu người dùng sau khi rà 40 trang: nút Thêm ở các mục Cài đặt lên cạnh tiêu đề; form Tạo phiếu, hàng hoá xếp hai cột; nút ở chi tiết danh mục, khách hàng rộng vừa chữ; M13 bỏ dòng nhóm khi nhóm chỉ có một quỹ; PM14 thêm quản lý ở trang riêng thay vì cạnh bảng; PM16 tiêu đề ghi "Cài đặt"; tên nhà trọ trên menu một dòng. Điện thoại không đổi, trừ M13 bỏ tên nhóm trùng. |
| 27/12/2026 | M12 trên máy tính: tab quỹ và thời gian chung một hàng, ô lọc giao dịch nằm cạnh tên danh sách, không để cột lọc bên trái. Người dùng thấy ba hàng điều khiển gần như trống; bảng giao dịch nhiều cột nên không thêm cột lọc. |
| 27/12/2026 | Trên điện thoại, tên trang, số tiền lớn, nhãn menu, tab và nút ngày có trần cỡ chữ theo bề ngang màn (mục 8.6), theo yêu cầu người dùng: phóng chữ 130% ở 360 px làm các chỗ này xuống hai dòng. Nội dung và ô nhập không giới hạn để người cần chữ to vẫn đọc được. |
| 27/12/2026 | Nút chọn thời gian, thẻ tổng của báo cáo trên máy tính và dòng thời gian ở file xuất, bản in chỉ ghi ngày, bỏ tên mục như "Tháng này" (M18), theo yêu cầu người dùng: chữ dài làm nút xuống hai dòng ở 360 px. Mục nhanh trong bảng chọn giữ nguyên. |
| 27/12/2026 | Rà 69 trang ở 360 px, theo yêu cầu người dùng: chữ trên giao diện thống nhất "Nhà trọ"; PM14 ghi "Tất cả nhà trọ", PM16 ghi "Cài đặt nhà trọ này"; nút xoá, khoá xuống cuối trang chi tiết; rút ngắn nhãn nút, gợi ý ô tìm, dòng sổ quỹ; giá trị dài xuống dòng vẫn căn phải; điện thoại không lặp khoảng ngày ở thẻ tổng báo cáo. |
| 27/12/2026 | M03 trên điện thoại bỏ biểu tượng trước tên hàng hoá, theo yêu cầu người dùng; máy tính vốn đã không hiện. |
| 26/12/2026 | Điện thoại: đầu các trang chính có dải nút Quản trị, Rửa xe, Nhà trọ cho người vào được nhiều phần (mục 3.2, 17.7); trước đây phải vào Thêm mới thấy. Thêm trang Quản trị gom mọi mục cài đặt. |
| 19/12/2026 | Tên trang và tiêu đề nhỏ có vạch đứng màu chính ở trước (mục 8.2); trên máy tính, phòng trọ dùng nút chuyển phần cùng kiểu với rửa xe (mục 17.7). |
| 18/12/2026 | M02 trên điện thoại bỏ nút Tạo đơn hàng lớn, vì nút Tạo đơn màu cam ở giữa thanh dưới đã đáp ứng F10 (mục 7). |
| 18/12/2026 | Báo mất mạng đổi từ dải vàng trên cùng sang nút nhỏ trên thanh đầu trang, để nội dung không bị đẩy xuống (mục 7, bảng trạng thái chung). |
| 18/12/2026 | Báo cáo M15–M17 thay dòng tổng ở đầu bảng bằng thẻ tổng; M15 thêm cột Tỷ trọng; thời gian ở cột lọc là một nút, hai ô ngày chỉ hiện khi Tuỳ chỉnh; đường dẫn M16, M17 đổi từ nút viền bo tròn sang chữ liên kết (máy tính) và dòng nhỏ dưới tiêu đề (điện thoại); M20 chia nhóm, thao tác người dùng gom vào nút ⋯ (mục 7, 8.4, quy tắc 20 ở mục 6). File xuất không đổi. |
| 18/12/2026 | Menu ngang máy tính của chủ tiệm nằm trên một hàng; Danh mục, Hàng hoá, Tồn kho chuyển vào nút **Thêm ▾** (mục 3.2). |
| 08/12/2026 | Menu ngang trên máy tính của chủ tiệm có thêm Danh mục, trước Hàng hoá (mục 3.2); đường dẫn ở M17 vẽ cấp trên thành nút viền bo tròn. |
| 08/12/2026 | Đổi tên gọi "thư mục" (nhóm hàng hoá) thành "danh mục" trong toàn bộ tài liệu và trên app. Chỉ đổi tên gọi, không đổi quy tắc. |
| 08/12/2026 | File xuất báo cáo theo danh mục không lặp số: danh mục có con thì không xuất dòng cha, chỉ xuất các con và dòng "Trực tiếp", để cộng cột ra đúng dòng tổng (mục 10.5). |
| 07/12/2026 | Nút Tạo đơn màu cam ở mọi nơi; máy tính bỏ nút Tạo đơn hàng lớn ở M02 (mục 8.1, M02); gọi "hàng hoá" thay "sản phẩm" trong toàn bộ tài liệu và trên giao diện (mục 8.7); menu dưới có biểu tượng, nhãn "Tài khoản tôi" ở menu dưới rút còn "Tài khoản" (mục 3.2). |
| 07/12/2026 | Trên máy tính, Cài đặt chuyển từ menu ngang vào nút tài khoản của chủ tiệm; khung nút tài khoản ghi thêm vai trò (mục 3.2). |
