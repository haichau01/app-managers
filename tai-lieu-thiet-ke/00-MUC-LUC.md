# Tài liệu thiết kế app quản lý rửa xe và đơn hàng

Phiên bản 1.32 · 08/12/2026 · Trạng thái: chờ chủ tiệm xem lại

| Phần | Nội dung | Chủ tiệm | Thiết kế | Lập trình |
|---|---|:---:|:---:|:---:|
| [1. Tổng quan và nghiệp vụ](01-tong-quan-va-nghiep-vu.md) | Mục 1–4: phạm vi, quyết định, phân quyền, điều hướng, luồng | Đọc | Đọc | Đọc |
| [2. Yêu cầu và tính toán](02-yeu-cau-va-tinh-toan.md) | Mục 5–6: yêu cầu F01–F49, nghiệm thu, công thức, ví dụ | Đọc mục 6 | Đọc | Đọc |
| [3. Màn hình và giao diện](03-man-hinh-va-giao-dien.md) | Mục 7–8: M01–M25, wireframe, màu, chữ, định dạng | Xem wireframe | Đọc | Đọc |
| [4. Dữ liệu và báo cáo](04-du-lieu-va-bao-cao.md) | Mục 9–10: bảng dữ liệu, ERD, dữ liệu mẫu, mẫu file xuất | Xem 9.5 và 10 | – | Đọc |
| [5. Vận hành và kế hoạch](05-van-hanh-va-ke-hoach.md) | Mục 11–15: chất lượng, lỗi, giai đoạn, đối chiếu, điểm cần xác nhận | Đọc 13 và 15 | Đọc 12 | Đọc |
| [6. Công nghệ và triển khai](06-cong-nghe-va-trien-khai.md) | Mục 16: C#, React, máy cá nhân, VPS, sao lưu | – | – | Đọc, cùng admin |

**Chủ tiệm** chỉ cần đọc và đánh dấu ở [Trang chủ tiệm duyệt](00-CHU-TIEM-DUYET.md).

**Tìm nhanh**

| Cần tìm | Mở |
|---|---|
| Quyết định và phân quyền | [Quyết định](01-tong-quan-va-nghiep-vu.md#16-các-quyết-định) · [Phân quyền](01-tong-quan-va-nghiep-vu.md#22-bảng-phân-quyền) |
| Luồng nghiệp vụ | [Trạng thái đơn hàng](01-tong-quan-va-nghiep-vu.md#41-trạng-thái-đơn-hàng) · [Luồng bán hàng](01-tong-quan-va-nghiep-vu.md#42-luồng-bán-hàng) · [Luồng thanh toán kết hợp](01-tong-quan-va-nghiep-vu.md#43-luồng-thanh-toán-kết-hợp) · [Luồng huỷ đơn](01-tong-quan-va-nghiep-vu.md#44-luồng-huỷ-đơn) · [Luồng báo cáo 3 cấp](01-tong-quan-va-nghiep-vu.md#45-luồng-báo-cáo-3-cấp) · [Luồng phụ thu công việc thêm](01-tong-quan-va-nghiep-vu.md#46-luồng-phụ-thu-công-việc-thêm) · [Luồng bắt đầu sử dụng](01-tong-quan-va-nghiep-vu.md#47-luồng-bắt-đầu-sử-dụng) · [Khách nợ](01-tong-quan-va-nghiep-vu.md#48-luồng-khách-nợ-yc-chi-tiết-đx) · [Kho, giá vốn](01-tong-quan-va-nghiep-vu.md#49-luồng-kho-và-giá-vốn-yc-chi-tiết-đx) · [Bán khi mất mạng](01-tong-quan-va-nghiep-vu.md#410-luồng-bán-khi-mất-mạng-đx) |
| Yêu cầu | [F01–F02](02-yeu-cau-va-tinh-toan.md#51-tài-khoản-và-phân-quyền) · [F03–F09](02-yeu-cau-va-tinh-toan.md#52-danh-mục-và-hàng-hoádịch-vụ) · [F10–F15](02-yeu-cau-va-tinh-toan.md#53-tạo-đơn-hàng) · [F16–F20](02-yeu-cau-va-tinh-toan.md#54-thanh-toán) · [F21–F24](02-yeu-cau-va-tinh-toan.md#55-danh-sách-đơn-hàng) · [F25–F29](02-yeu-cau-va-tinh-toan.md#56-sổ-quỹ) · [F30–F34](02-yeu-cau-va-tinh-toan.md#57-báo-cáo-thời-gian-xuất-file) · [F35–F38](02-yeu-cau-va-tinh-toan.md#58-chung) · [F39–F47](02-yeu-cau-va-tinh-toan.md#510-danh-mục-con-công-nợ-kho) · [F48–F49](02-yeu-cau-va-tinh-toan.md#511-bán-khi-mất-mạng) |
| Nghiệm thu, công thức | [NT01–NT26](02-yeu-cau-va-tinh-toan.md#59-danh-sách-nghiệm-thu) · [Quy tắc tính](02-yeu-cau-va-tinh-toan.md#61-quy-tắc) · [Công nợ](02-yeu-cau-va-tinh-toan.md#65-công-nợ) · [Kho, giá vốn](02-yeu-cau-va-tinh-toan.md#66-kho-và-giá-vốn) |
| Bán hàng | [M02 Tổng quan](03-man-hinh-va-giao-dien.md#m02-tổng-quan) · [M03 Tạo đơn, chọn hàng hoá/dịch vụ](03-man-hinh-va-giao-dien.md#m03-tạo-đơn-chọn-hàng-hoádịch-vụ) · [M04 Giỏ hàng/chi tiết đơn đang tạo](03-man-hinh-va-giao-dien.md#m04-giỏ-hàngchi-tiết-đơn-đang-tạo) · [M05 Sửa dòng hàng](03-man-hinh-va-giao-dien.md#m05-sửa-dòng-hàng) · [M06 Thanh toán](03-man-hinh-va-giao-dien.md#m06-thanh-toán) · [M07 Thanh toán thành công](03-man-hinh-va-giao-dien.md#m07-thanh-toán-thành-công) · [M08 Danh sách đơn hàng](03-man-hinh-va-giao-dien.md#m08-danh-sách-đơn-hàng) · [M09 Chi tiết đơn và huỷ đơn](03-man-hinh-va-giao-dien.md#m09-chi-tiết-đơn-và-huỷ-đơn) · [M25 Chờ đồng bộ](03-man-hinh-va-giao-dien.md#m25-chờ-đồng-bộ-và-đơn-chờ-xử-lý) |
| Quản lý, quỹ | [M01 Đăng nhập](03-man-hinh-va-giao-dien.md#m01-đăng-nhập) · [M10 Quản lý danh mục](03-man-hinh-va-giao-dien.md#m10-quản-lý-danh-mục) · [M11 Danh sách hàng hoá và form thêm/sửa](03-man-hinh-va-giao-dien.md#m11-danh-sách-hàng-hoá-và-form-thêmsửa) · [M12 Sổ quỹ 3 tab](03-man-hinh-va-giao-dien.md#m12-sổ-quỹ-3-tab) · [M13 Chi tiết quỹ và tài khoản](03-man-hinh-va-giao-dien.md#m13-chi-tiết-quỹ-và-tài-khoản) · [M14 Tạo phiếu thu/chi/chuyển quỹ](03-man-hinh-va-giao-dien.md#m14-tạo-phiếu-thuchichuyển-quỹ) · [M20 Cài đặt](03-man-hinh-va-giao-dien.md#m20-cài-đặt) |
| Khách nợ, kho | [M21 Khách hàng và công nợ](03-man-hinh-va-giao-dien.md#m21-khách-hàng-và-công-nợ) · [M22 Thu nợ](03-man-hinh-va-giao-dien.md#m22-thu-nợ) · [M23 Tồn kho](03-man-hinh-va-giao-dien.md#m23-tồn-kho) · [M24 Phiếu kho](03-man-hinh-va-giao-dien.md#m24-phiếu-nhập-hàng-kiểm-kho-tồn-ban-đầu) |
| Báo cáo | [M15 Báo cáo theo danh mục (cấp 1)](03-man-hinh-va-giao-dien.md#m15-báo-cáo-theo-danh-mục-cấp-1) · [M16 Báo cáo theo hàng hoá (cấp 2)](03-man-hinh-va-giao-dien.md#m16-báo-cáo-theo-hàng-hoá-cấp-2) · [M17 Các hoá đơn chứa một hàng hoá (cấp 3)](03-man-hinh-va-giao-dien.md#m17-các-hoá-đơn-chứa-một-hàng-hoá-cấp-3) · [M18 Bộ chọn thời gian](03-man-hinh-va-giao-dien.md#m18-bộ-chọn-thời-gian) · [M19 Xuất báo cáo](03-man-hinh-va-giao-dien.md#m19-xuất-báo-cáo) |
| Dữ liệu | [ERD](04-du-lieu-va-bao-cao.md#92-sơ-đồ-erd) · [Các bảng](04-du-lieu-va-bao-cao.md#93-chi-tiết-các-bảng) · [Dữ liệu ban đầu](04-du-lieu-va-bao-cao.md#95-dữ-liệu-ban-đầu) |
| Kế hoạch, đối chiếu | [Giai đoạn](05-van-hanh-va-ke-hoach.md#131-bản-đầu) · [Bảng đối chiếu](05-van-hanh-va-ke-hoach.md#14-bảng-đối-chiếu) · [Trường hợp đặc biệt](05-van-hanh-va-ke-hoach.md#12-trường-hợp-đặc-biệt-và-cách-xử-lý-lỗi) |
| Công nghệ, máy chủ | [Công nghệ](06-cong-nghe-va-trien-khai.md#161-công-nghệ) · [Điểm dễ sai](06-cong-nghe-va-trien-khai.md#162-điểm-dễ-sai-khi-lập-trình-đx) · [Máy cá nhân](06-cong-nghe-va-trien-khai.md#163-giai-đoạn-a-máy-tính-cá-nhân) · [VPS, cloud](06-cong-nghe-va-trien-khai.md#164-giai-đoạn-b-vps-hoặc-cloud) · [Ngân sách](06-cong-nghe-va-trien-khai.md#167-ngân-sách-vận-hành) |
| Ảnh tham chiếu | [Phụ lục A](05-van-hanh-va-ke-hoach.md#phụ-lục-a-ảnh-và-video-tham-chiếu) |

Các sơ đồ viết bằng Mermaid (cách vẽ sơ đồ bằng chữ). Để thấy hình, mở file bằng công cụ hỗ trợ Mermaid, ví dụ GitHub.

**Thay đổi ở phiên bản 1.32** (08/12/2026): menu ngang trên máy tính của chủ tiệm có thêm Danh mục, trước Hàng hoá (mục 3.2); đường dẫn ở M17 vẽ cấp trên thành nút viền bo tròn. Người dùng chốt ngày 08/12/2026. Chỗ sửa có ghi chú *(Sửa ở 1.32)* hoặc *(thêm ở 1.32)*.

**Thay đổi ở phiên bản 1.31** (08/12/2026): đổi tên gọi "thư mục" (nhóm hàng hoá) thành "danh mục" trong toàn bộ tài liệu và trên app, theo yêu cầu người dùng ngày 08/12/2026. Chỉ đổi tên gọi, không đổi quy tắc. Các phiên bản trước viết "thư mục" thì đọc là "danh mục".

**Thay đổi ở phiên bản 1.30** (08/12/2026): file xuất báo cáo theo danh mục không lặp số: danh mục có con thì không xuất dòng cha, chỉ xuất các con và dòng "Trực tiếp", để cộng cột ra đúng dòng tổng (mục 10.5). Người dùng chốt ngày 08/12/2026. Chỗ sửa có ghi chú *(Sửa ở 1.30)*.

**Thay đổi ở phiên bản 1.29** (07/12/2026): nút Tạo đơn màu cam ở mọi nơi; máy tính bỏ nút Tạo đơn hàng lớn ở M02 (mục 8.1, M02); gọi "hàng hoá" thay "sản phẩm" trong toàn bộ tài liệu và trên giao diện (mục 8.7); menu dưới có biểu tượng, nhãn "Tài khoản tôi" ở menu dưới rút còn "Tài khoản" (mục 3.2). Người dùng chốt ngày 07/12/2026, khi rà giao diện ([rà soát](../work/2026-12-07-ra-soat-giao-dien.md)). Chỗ sửa có ghi chú *(Sửa ở 1.29)* hoặc *(Thêm ở 1.29)*; chữ "hàng hoá" thay ở mọi chỗ, không ghi chú từng chỗ.

**Thay đổi ở phiên bản 1.28** (07/12/2026): trên máy tính, Cài đặt chuyển từ menu ngang vào nút tài khoản của chủ tiệm; khung nút tài khoản ghi thêm vai trò (mục 3.2). Người dùng yêu cầu ngày 07/12/2026. Chỗ sửa có ghi chú *(Sửa ở 1.28)* hoặc *(thêm ở 1.28)*.

**Thay đổi ở phiên bản 1.27** (07/12/2026): đơn bán thử còn sót trên điện thoại sau lần xoá dữ liệu thử, và cách xác nhận lệnh xoá. Người dùng chốt ngày 07/12/2026, khi rà giai đoạn 5 ([rà soát](../work/2026-12-07-ra-soat-giai-doan-5.md)). Chỗ sửa có ghi chú *(Thêm ở 1.27)* hoặc *(Sửa ở 1.27)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T51 | Đơn ngoại tuyến có giờ bán trước lần xoá dữ liệu thử gần nhất là đơn **bị vướng**, vào Chờ xử lý để chủ tiệm bỏ | Phiên kết thúc mà không tự đăng xuất (người khác đăng nhập trên máy, bị khoá, đổi mật khẩu, bỏ không 30 ngày) thì máy vẫn giữ đơn bán thử. Gửi lên sau khi xoá, đơn sẽ thành hoá đơn thật | Mục 4.7 bước 5, 4.10 quy tắc 5 |
| T52 | Lệnh xoá dữ liệu thử vẫn chạy lại được, nhưng in tên tiệm, tên cơ sở dữ liệu, số hoá đơn sẽ xoá và bắt gõ lại tên cơ sở dữ liệu | Lệnh ở bộ thử và bộ thật giống hệt nhau, gõ nhầm danh mục là xoá dữ liệu thật | Mục 4.7 bước 5 |

**Thay đổi ở phiên bản 1.26** (07/12/2026): PDF lưu từ bản in của app, không dùng thư viện PDF. Người dùng cho tự chốt theo đề xuất ngày 07/12/2026 khi làm giai đoạn 4 ([kế hoạch](../work/2026-12-07-ke-hoach-giai-doan-4.md), D1); **cần người dùng xem lại**. Chỗ sửa có ghi chú *(Sửa ở 1.26)* hoặc *(Thêm ở 1.26)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T50 | M19 có hai nút: **Tải Excel** và **In hoặc lưu PDF**. PDF lưu bằng "Lưu thành PDF" trong hộp thoại in, từ bản in khổ A4 của app; số trang do trình duyệt in | Thư viện PDF miễn phí cho thương mại không còn: PDFsharp/MigraDoc từ bản 6.5 là AGPL, QuestPDF chỉ miễn phí khi doanh thu dưới mức, iText là AGPL. Bản in còn dùng chung cho nút In | M19, mục 10.1, 16.1 |

**Thay đổi ở phiên bản 1.25** (06/12/2026): danh sách dài trên máy tính chia trang vừa một màn. Người dùng chốt ngày 06/12/2026 khi thử M11. Chỗ sửa có ghi chú *(Sửa ở 1.25)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T49 | Máy tính: danh sách dài (M08, M11, M12, M17, M21, M23, lịch sử nhập xuất) mỗi trang vừa một màn, không cuộn, thay cho 50 dòng mỗi trang; thanh chuyển trang có Đầu, Trước, ô gõ số trang, Sau, Cuối. M08, M12 thay tiêu đề ngày bằng cột ngày giờ. Điện thoại và nhật ký M20 giữ Xem thêm | Chủ tiệm muốn thấy cả trang và thanh chuyển trang cùng lúc, không phải cuộn; gõ số trang nhanh hơn khi có nhiều trang | Mục 8.4, M08, M17 |

**Thay đổi ở phiên bản 1.24** (06/12/2026): huỷ hoá đơn, phiếu nhập của lần theo dõi kho trước. Người dùng chốt ngày 06/12/2026, khi rà giai đoạn 3 ([rà soát](../work/2026-12-06-ra-soat-giai-doan-3.md)). Chỗ sửa có ghi chú *(Thêm ở 1.24)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T47 | Huỷ hoá đơn hay phiếu nhập ghi trước lần bật theo dõi kho gần nhất: không đổi kho. Ví dụ: tồn 10, bán 2, kiểm kho về 0, tắt, bật, tồn ban đầu 5, huỷ hoá đơn cũ thì tồn vẫn 5 | Tồn ban đầu là số đếm thực tế; cộng, trừ biến động của lần theo dõi trước làm tồn sai so với kệ | Mục 6.6 quy tắc 4, 7 |
| T48 | Huỷ phiếu nhập khi hàng đang tắt theo dõi: không đổi kho, vẫn huỷ phiếu chi đi kèm | Giống huỷ hoá đơn khi tắt theo dõi (quy tắc 4) | Mục 6.6 quy tắc 7 |

**Thay đổi ở phiên bản 1.23** (06/12/2026): ba điểm của ghi nợ khi thanh toán. Người dùng chốt ngày 06/12/2026, khi làm giai đoạn 3, bước 4. Chỗ sửa có ghi chú *(Thêm ở 1.23)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T44 | Khách đã ngừng dùng thì không ghi nợ được, kể cả chủ tiệm | Khách ngừng dùng không còn hiện để chọn; nợ mới phải thuộc khách đang theo dõi | Mục 4.8 |
| T45 | Đã trả đủ mà vẫn bật Ghi nợ: máy chủ từ chối | Không gắn khách nợ vào hoá đơn không có nợ | M06 |
| T46 | Tên, số điện thoại, biển số trên hoá đơn giữ như người bán nhập; không tự chép từ khách nợ | Hoá đơn ghi đúng điều người bán thấy lúc bán | Mục 4.8 |

**Thay đổi ở phiên bản 1.22** (06/12/2026): giới hạn số tiền ở M13, M14 và chặn phiếu vào quỹ ngừng dùng. Người dùng chốt ngày 06/12/2026, khi làm giai đoạn 3, bước 1–2. Chỗ sửa có ghi chú *(Thêm ở 1.22)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T42 | Số dư ban đầu và số tiền phiếu thu, chi, chuyển quỹ tối đa 999.999.999.999đ (số dư ban đầu tính cả chiều âm) | Số lớn hơn thì app trên điện thoại có thể đọc sai | M13, M14 |
| T43 | Không tạo phiếu thu, chi, chuyển quỹ vào quỹ đã ngừng dùng. Phiếu đã ghi vẫn huỷ được | Tài khoản ngừng dùng không còn nhận hay trả tiền | M14 |

**Thay đổi ở phiên bản 1.21** (06/12/2026): dời xuất file báo cáo quỹ và công nợ sang giai đoạn 4. Người dùng chốt ngày 06/12/2026, khi lên kế hoạch giai đoạn 3 ([kế hoạch](../work/2026-12-06-ke-hoach-giai-doan-3.md)). Chỗ sửa có ghi chú *(Sửa ở 1.21)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T41 | Xuất file báo cáo quỹ (F29) và công nợ (F43) làm ở giai đoạn 4, cùng xuất báo cáo bán hàng. Giai đoạn 3 vẫn có đủ số trên màn hình | Chọn thư viện Excel, PDF và làm màn M19 một lần cho mọi báo cáo | Mục 13.1 |

**Thay đổi ở phiên bản 1.20** (06/12/2026): thu ngân nhận hoá đơn khi gửi lại thanh toán sang ngày sau. Người dùng chốt ngày 06/12/2026, khi lên kế hoạch giai đoạn 2 ([kế hoạch](../work/2026-12-06-ke-hoach-giai-doan-2.md)). Chỗ sửa có ghi chú *(Thêm ở 1.20)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T40 | Thu ngân gửi lại lần thanh toán sang ngày sau vẫn nhận đủ hoá đơn, nếu chính người đó đã thu | Mạng chậm qua 0 giờ: mục 4.3 trả hoá đơn cũ, nhưng 2.2 không cho thu ngân xem hoá đơn ngày khác. Người bán phải thấy đơn đã thu để không thu tiền lần nữa | Mục 2.2, 4.3 bước 2 |

**Thay đổi ở phiên bản 1.19** (06/12/2026): giới hạn thử đăng nhập, giá vốn, giảm giá 0, thu thiếu khi giảm %. Người dùng chốt ngày 06/12/2026, khi rà giai đoạn 1 ([rà soát](../work/2026-12-06-ra-soat-giai-doan-1.md)). Chỗ sửa có ghi chú *(Sửa ở 1.19)* hoặc *(Thêm ở 1.19)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T36 | Thay T21: chặn theo địa chỉ cùng tên đăng nhập (10 lần trong 15 phút); mọi tên từ một địa chỉ cộng lại quá 60 lần thì chặn cả địa chỉ | Máy chủ có thể thấy mọi điện thoại chung một địa chỉ; chỉ chia theo địa chỉ thì một người chặn được việc đăng nhập của cả tiệm | Mục 11.3, M01 |
| T37 | Giá vốn từ 0, tối đa 4 số lẻ, dấu chấm ngăn nghìn, dấu phẩy là số lẻ | Gõ "185.000" từng bị hiểu là 185đ, lợi nhuận sai nghìn lần | Mục 5.2 |
| T38 | Giảm giá mặc định 0đ hoặc 0% coi như không giảm | Dòng đơn không hiện "Giảm 0đ" vô nghĩa | Mục 5.2 |
| T39 | Thu thiếu ở đơn giảm cả đơn theo %: đổi sang giảm VNĐ, cộng thêm phần thiếu | Giữ % thì số tiền giảm không còn bằng làm tròn(tổng × %), khó kiểm tra | Mục 4.10, quy tắc 8 |

**Thay đổi ở phiên bản 1.18** (05/12/2026): giảm giá khi nhập giá lúc bán, công tắc theo dõi kho ở M11. Người dùng chốt ngày 05/12/2026, khi lên kế hoạch bước 9 giai đoạn 1 ([kế hoạch](../work/2026-12-05-buoc-9-san-pham.md)). Chỗ sửa có ghi chú *(Sửa ở 1.18)* hoặc *(Thêm ở 1.18)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T34 | Bật **Nhập giá khi bán** thì giảm giá mặc định bị xoá khi lưu | Giảm giá ẩn mà vẫn áp dụng thì người bán không biết vì sao giá bị giảm | Mục 5.2 |
| T35 | Công tắc **Theo dõi tồn kho** ở M11 chỉ hiện từ giai đoạn 3 | Bật công tắc phải mở M24 nhập tồn ban đầu, mà M24 làm ở giai đoạn 3 | M11 |

**Thay đổi ở phiên bản 1.17** (05/12/2026): sắp xếp và ẩn danh mục ở M10. Người dùng chốt ngày 05/12/2026, khi lên kế hoạch bước 8 giai đoạn 1 ([kế hoạch](../work/2026-12-05-buoc-8-thu-muc.md)). Chỗ sửa có ghi chú *(Sửa ở 1.17)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T32 | Sắp xếp danh mục bằng Lên trên, Xuống dưới trong menu ⋯, thay cho kéo ☰ | Kéo trên điện thoại dễ nhầm với cuộn; người dùng trình đọc màn hình không kéo được; không cần thêm thư viện | M10 |
| T33 | Ẩn danh mục cha thì con không hiện ở M03, nhưng mỗi con giữ trạng thái ẩn riêng; hiện lại cha thì con trở về như trước | Hiện lại cha không phải hiện từng con bằng tay, và con đã tự ẩn trước đó vẫn ẩn | M10 |

**Thay đổi ở phiên bản 1.16** (05/12/2026): làm rõ quản lý người dùng và nhật ký ở M20. Người dùng chốt ngày 05/12/2026, khi lên kế hoạch bước 7 giai đoạn 1 ([kế hoạch](../work/2026-12-05-buoc-7-cai-dat-nguoi-dung.md)). Chỗ sửa có ghi chú *(Thêm ở 1.16)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T28 | Sửa người dùng chỉ đổi họ tên và vai trò; tên đăng nhập không đổi. Không hạ được chủ tiệm cuối cùng xuống thu ngân | Nhật ký và người dùng nhớ theo tên đăng nhập. Hạ chủ tiệm cuối cùng thì không ai vào được Cài đặt, giống khoá chủ tiệm cuối cùng | M20 |
| T29 | Chủ tiệm không tự khoá, tự đổi vai trò, tự đặt lại mật khẩu của mình ở M20 | Tránh tự đăng xuất hay mất quyền vì bấm nhầm; đổi mật khẩu của mình đã có Đổi mật khẩu (hỏi mật khẩu hiện tại) | M20 |
| T30 | Đặt lại mật khẩu: chủ tiệm gõ mật khẩu mới hai lần; mọi phiên của người đó kết thúc | Giống lệnh `reset-password` trên máy chủ; gõ hai lần để không đặt nhầm | M20 |
| T31 | Nhật ký mới nhất trước, lọc theo khoảng ngày và người | Tìm nhanh ai đã làm gì trong một ngày | M20 |

**Thay đổi ở phiên bản 1.15** (05/12/2026): tách tên người dùng thành họ và tên; nút tài khoản trên menu ngang. Người dùng đồng ý ngày 05/12/2026 ([kế hoạch](../work/2026-12-05-ho-ten-nguoi-dung.md)). Chỗ sửa có ghi chú *(Thêm ở 1.15)* hoặc *(Sửa ở 1.15)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T26 | Bảng `nguoi_dung`: `ten_hien_thi` thay bằng `ho_dem` (không bắt buộc) và `ten_rieng` (bắt buộc), mỗi trường tối đa 50 ký tự | Góc menu hiện tên ngắn "Lan", chỗ khác hiện họ tên đầy đủ để phân biệt người trùng tên | Mục 9.3, M20 |
| T27 | Menu ngang của cả hai vai trò có nút tài khoản ở góc phải: hình tròn chữ cái đầu, tên, ▾; bấm mở họ tên, Đổi mật khẩu, Đăng xuất. Thu ngân trên máy tính không còn mục "Tài khoản tôi" | Menu ngang của chủ tiệm không có chỗ cho hai việc này; cùng một nút cho hai vai trò thì dễ nhận ra ai đang đăng nhập | Mục 3.2 |

**Thay đổi ở phiên bản 1.14** (05/12/2026): thêm chặn dò mật khẩu ở M01 và mục 11.3, ngoại lệ nút chính ở mục 8.3, câu dải mất mạng trước giai đoạn 4 ở mục 7.0. Người dùng đồng ý ngày 05/12/2026, khi review bước 6 giai đoạn 1. Chỗ sửa có ghi chú *(Thêm ở 1.14)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T21 | Một máy thử đăng nhập hoặc đổi mật khẩu quá 10 lần trong 15 phút thì tạm chặn máy đó | Người lạ trong Wi-Fi tiệm biết tên đăng nhập là khoá được chủ tiệm mãi, và gửi dồn làm máy chủ chậm | M01, mục 11.3. Thay bằng T36 ở 1.19 |
| T22 | Đổi mật khẩu nhập sai mật khẩu hiện tại thì tính vào 5 lần sai | Người cầm máy đang đăng nhập không được thử mật khẩu mãi | Mục 11.3 |
| T23 | Tên không có thật cũng đếm 5 lần sai rồi báo khoá tạm | Câu "Đã nhập sai 5 lần" không còn cho người lạ biết tên nào có thật (F01) | M01 |
| T24 | Nút chính của form ngắn nằm ngay dưới ô cuối | Bàn phím dễ che nút cố định dưới, nhất là trên iPhone | Mục 8.3 |
| T25 | Trước giai đoạn 4, dải mất mạng chỉ ghi "Đang ngoại tuyến. Kiểm tra kết nối mạng." | Chưa bán được khi mất mạng, câu "Đơn sẽ lưu trên máy này" sẽ hứa sai | Mục 7.0 |

**Thay đổi ở phiên bản 1.13** (05/12/2026): sửa chữ số ở mục 8.2, thêm độ bo góc ở mục 8.3. Người dùng đồng ý ngày 05/12/2026. Chỗ sửa có ghi chú *(Sửa ở 1.13)* hoặc *(Thêm ở 1.13)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T17 | Số tiền và số trong bảng dùng Be Vietnam Pro, căn phải; bỏ yêu cầu chữ số rộng bằng nhau | Be Vietnam Pro không có chữ số rộng bằng nhau (bật kiểu chữ số đều cũng không đổi). Người dùng chọn một phông cho cả app, chấp nhận cột số chỉ gần thẳng | Mục 8.2 |
| T18 | Nút, ô nhập, thẻ và mục menu bo góc 12 px | Người dùng muốn giao diện mềm mại hơn | Mục 8.3 |

**Thay đổi ở phiên bản 1.12** (05/12/2026): đổi phông chữ ở mục 8.2. Người dùng đồng ý ngày 05/12/2026. Chỗ sửa có ghi chú *(Sửa ở 1.12)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T16 | Phông chung là Be Vietnam Pro, đóng gói cùng app; chưa tải xong thì dùng phông có sẵn của thiết bị | Người dùng chọn phông này. Đóng gói cùng app để chạy được khi mất mạng và không phải mở CSP cho trang phông bên ngoài | Mục 8.2 |

**Thay đổi ở phiên bản 1.11** (05/12/2026): sửa dữ liệu ban đầu ở mục 9.5. Người dùng đồng ý ngày 05/12/2026, khi làm lệnh `init` (bước 4 giai đoạn 1). Chỗ sửa có ghi chú *(Sửa ở 1.11)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T15 | Nhớt (lít) và Nước kính nạp sẵn với theo dõi tồn kho **tắt**; chủ tiệm bật và nhập tồn ban đầu khi có phần kho (giai đoạn 3) | Kho và màn nhập tồn M24 thuộc giai đoạn 3, công tắc theo dõi kho ẩn đến lúc đó (T5). Bật sẵn thì mỗi lần bán trừ kho thành âm và giá vốn bằng 0, báo cáo lợi nhuận sai | Mục 9.5 |

**Thay đổi ở phiên bản 1.10** (04/12/2026): sửa 2 bảng ở mục 9.3. Người dùng đồng ý ngày 04/12/2026 (câu T3, T14 ở [thiết kế source base](../work/2026-12-04-thiet-ke-source-base.md#13-quyết-định-và-câu-hỏi-còn-mở)). Mỗi chỗ sửa có ghi chú *(Thêm ở 1.10)* hoặc *(Sửa ở 1.10)*.

| # | Thay đổi | Vì sao | Ở đâu |
|---|---|---|---|
| T3 | `nhat_ky` thêm `nguon` (NGUOI_DUNG / ADMIN / HE_THONG); `nguoi_dung_id` chỉ bắt buộc khi NGUOI_DUNG | Lệnh admin trên máy chủ (tạo chủ tiệm đầu tiên, đặt lại mật khẩu) không có người dùng đăng nhập. Ghi rõ nguồn để nhật ký không có dòng "không biết ai làm" | Mục 9.3 |
| T14 | `phieu_thu_no` thêm `cach_tru` (CU_NHAT_TRUOC / MOT_HOA_DON) | Gửi lại phiếu thu nợ cùng mã (N31) cần biết người dùng đã chọn cách trừ nào. Nếu không lưu, máy chủ không phân biệt được "gửi lại" với "đổi sang trừ một hoá đơn" | Mục 9.3 |

**Thay đổi ở phiên bản 1.9** (04/12/2026): thêm 4 quy tắc N31–N34. Người dùng đồng ý ngày 04/12/2026, sau [rà soát thiết kế source base](../work/2026-12-04-ra-soat-thiet-ke-app-managers.md). Lý do chung: tài liệu 1.8 chưa nói các tình huống này, nên lập trình có thể làm sai tiền, sai kho hoặc mất sửa đổi. Mỗi chỗ thêm có ghi chú *(Thêm ở 1.9…)*.

| # | Quy tắc | Vì sao thêm | Ở đâu |
|---|---|---|---|
| N31 | Gửi lại phiếu thu nợ, phiếu kho, phiếu quỹ với **cùng mã chống trùng nhưng khác nội dung**: từ chối, cho xem phiếu đã ghi | Phiếu bị treo, người dùng sửa số tiền rồi gửi lại. Nếu máy chủ trả phiếu cũ, người dùng tưởng đã ghi số mới | Mục 16.2, NT19, trường hợp 42 |
| N32 | Gửi lại Lưu tạm: giống hệt thì thành công; khác nội dung thì xét như một lần sửa, theo phiên bản | Mã chống trùng của đơn giữ suốt đời đơn. Nếu coi mọi lần gửi trùng mã là gửi lại thì lần sửa sau bị mất | Mục 4.3 |
| N33 | Hai máy cùng huỷ một phiếu: chỉ huỷ một lần, máy sau thấy trạng thái mới | Huỷ phiếu nhập hai lần sẽ trừ kho hai lần; huỷ phiếu thu nợ cùng lúc huỷ hoá đơn có thể hoàn tiền sai | Mục 16.2, trường hợp 43 |
| N34 | Hai chủ tiệm khoá nhau cùng lúc: máy chủ xét lần lượt, luôn còn ít nhất một chủ tiệm | Mục 2.1 có quy tắc nhưng chưa nói khi làm cùng lúc; nếu kiểm tra song song thì cả hai cùng bị khoá | Mục 2.1, trường hợp 44 |

**Thay đổi ở phiên bản 1.8:** chủ tiệm đồng ý N20–N22, N24–N29; thêm quy tắc tự lưu và quy trình ghi giấy khi cúp điện (mục 4.10); thêm đề xuất N30.

**Thay đổi ở phiên bản 1.7:** sửa 14 điểm sau khi rà soát: chống trùng phiếu quỹ; đơn ghi nợ mất mạng; gửi hộ đơn chờ; mốc giờ của đơn ngoại tuyến; hoàn kho khi huỷ; tồn ban đầu; đơn vướng lệch tiền; đăng xuất; chia phần lệch giảm giá; bảng bộ đếm, thiết bị; nhật ký; sửa khách hàng. Thêm NT24–NT26 và đề xuất N24–N29. Chi tiết ở [nhật ký công việc](../work/2026-12-03-ra-soat-thiet-ke-1.7.md).

**Thay đổi ở phiên bản 1.6:** chốt N23: chạy local bằng IP nội bộ, chưa mua tên miền; VPS và tên miền chỉ thiết kế sẵn.

**Thay đổi ở phiên bản 1.5:** bán khi mất mạng (F48, F49, M25, NT21–NT23); bán thật trên máy cá nhân; chốt X3, X14–X17, N8, N10–N19; thêm đề xuất N20–N23.

**Thay đổi ở phiên bản 1.4:** thêm danh mục con, khách nợ, tồn kho và giá vốn (F39–F47, M21–M24, NT15–NT20); đổi trạng thái "Đã thanh toán" thành "Hoàn tất"; thêm ngân sách vận hành.

**Thay đổi ở phiên bản 1.3:** chốt C#, React và hướng triển khai; thêm phần 6; thêm câu hỏi X14, X15.

**Thay đổi ở phiên bản 1.2:** chốt X12, X13, N9; thay sao lưu mỗi ngày bằng sao lưu liên tục, tối thiểu 2 giờ một lần.

**Thay đổi ở phiên bản 1.1:** chống thu tiền hai lần, Huỷ và tạo lại, quyền xem đơn huỷ của thu ngân, cách chọn hình thức ở M06, dữ liệu phiên đăng nhập, thứ tự giai đoạn, mức ưu tiên, trang chủ tiệm duyệt, phụ lục ảnh. Các đề xuất mới là N8–N13 ở [mục 15.3](05-van-hanh-va-ke-hoach.md#153-đang-làm-theo-đề-xuất-có-thể-đổi).
