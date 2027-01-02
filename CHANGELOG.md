# Lịch sử phiên bản

Ghi những thay đổi mà người dùng hoặc người quản trị cần biết, bản mới nhất ở trên. Mỗi phiên bản có một thẻ Git cùng số, ví dụ `v1.0.0`. Cách phát hành ở [quy ước code](docs/code-conventions.md#7-phát-hành-phiên-bản).

## Chưa phát hành

**Phải chạy `migrate`** trước khi chạy bản này, vì có thêm vai trò mới, loại chi và phần xoá phòng, hàng hoá, nhà trọ, hoá đơn. Bản sao lưu tải từ bản cũ, cả rửa xe và nhà trọ, không nạp được vào bản này: cập nhật xong nên tải bản mới ngay.

- **Xoá mọi thứ nhập được, có Thùng rác:** rửa xe và nhà trọ. Trước khi xoá, app cho xem quỹ, doanh thu, nợ, kho thay đổi bao nhiêu. Khôi phục được trong 30 ngày, sau đó mất hẳn. Mục đã dùng chỉ cấp cao nhất và Quản trị xoá được.
  - Khách hàng, phòng, khách thuê, nhà trọ, hoá đơn, phiếu: mất luôn dữ liệu đi cùng, kể cả trong báo cáo cũ.
  - Hàng hoá, danh mục, tài khoản ngân hàng, hình thức thanh toán, loại chi, phí dịch vụ, người dùng: hoá đơn và phiếu cũ giữ nguyên.
- **Bỏ chuyển tiền giữa các nhà trọ:** các nhà trọ hoàn toàn riêng nhau. Phiếu chuyển cũ giữ nguyên số tiền, mỗi nhà trọ tự huỷ hoặc xoá phiếu của mình.
- **Cập nhật từ bản đã có xoá phòng, nhà trọ:** sao lưu trước khi chạy `migrate`. Nhà trọ đã xoá trước khi có Thùng rác sẽ mất hẳn. Phòng đã xoá sẽ kéo theo hợp đồng, hoá đơn, phiếu vào Thùng rác nên **báo cáo cũ giảm**; muốn giữ thì khôi phục phòng trong 30 ngày kể từ ngày đã xoá.
- **Nút ở đầu trang:** trang hàng hoá, danh mục, phòng và cài đặt nhà trọ gom mọi nút vào một hàng ở đầu trang, máy tính ngang với tên trang.
- **Phiếu chi có loại chi:** chọn từ danh sách, tự thêm loại mới ngay lúc tạo phiếu hoặc ở Cài đặt → Loại chi.
- **Báo cáo khoản chi:** tổng tiền theo từng loại chi và từng nhóm hàng nhập, xuất Excel và in.
- **Trả phòng:** ô nước cuối không còn tự hiện ",0" và báo lỗi khi tháng đó đã có hoá đơn.
- **Dễ đọc hơn trên điện thoại:** nhãn nút, sổ quỹ, báo cáo gọn hơn; nút xoá, khoá nằm cuối trang. Mục "Quản trị phòng trọ" đổi tên thành "Tất cả nhà trọ", "Quản trị nhà trọ" thành "Cài đặt nhà trọ này".
- **Nút chọn thời gian** chỉ ghi ngày, ví dụ "01/12/2026 – 27/12/2026"; bấm vào vẫn chọn nhanh Hôm nay, Tuần này, Tháng này.
- **Bảng báo cáo trên máy tính:** cột tên danh mục, hàng hoá, nhà trọ rộng hơn, không còn mỗi dòng một từ; bảng hoá đơn của một hàng hoá không còn đẩy cả trang cuộn ngang.
- **Điện thoại phóng chữ to:** menu trên, menu dưới, tên trang và bảng Chọn thời gian vẫn nằm một dòng; nội dung vẫn to theo cài đặt máy.
- **Sổ quỹ trên máy tính** gọn hơn, thấy nhiều giao dịch hơn; "Cuối kỳ" nổi bật. Menu vẫn sáng mục đang xem khi mở trang con, ví dụ Báo cáo → Khoản chi.
- **Máy tính gọn hơn:** nút Thêm ở Cài đặt nằm trên cùng, form xếp hai cột, nút không còn kéo dài hết màn, Số dư các quỹ không lặp tên.
- **Vai trò Quản trị:** mọi quyền ở rửa xe và nhà trọ, gồm cả sao lưu. Tạo ở Người dùng.
- **Điện thoại:** đầu trang có nút chuyển Quản trị, Rửa xe, Nhà trọ; có biểu tượng app riêng cho iPhone.
- **iPhone:** đầu trang không còn bị mờ khi mở app từ Màn hình chính.
- **Tạo đơn trên điện thoại:** bỏ biểu tượng trước tên hàng hoá.
- **Máy tính:** menu nhà trọ không còn thanh cuộn ngang; mục "Quản trị nhà trọ" trên menu ghi gọn là "Quản trị".
- **Cho thuê phòng gọn hơn:** gõ thẳng tên khách, nhập cọc ngay ở trang phòng. Bỏ ngày hết hạn, kể cả ở hợp đồng cũ và phần Cần làm.
- **Tiền phòng luôn đủ một tháng**, kể cả tháng khách vào hoặc trả phòng. Hoá đơn đã tạo giữ nguyên.
- **Nhà trọ mới** mặc định nước khoán 100.000đ mỗi phòng. Nhà trọ đang có thì đổi ở Quản trị nhà trọ.
- **Thanh toán rửa xe:** tự có sẵn Tiền mặt và Chuyển khoản khi tiệm chưa có hình thức nào.
- **Nhân đôi** phòng, đơn hàng, hàng hoá; **xem trước** hoá đơn.

## 1.0.0 (20/12/2026)

Bản đầu tiên.

### Có gì

- **Rửa xe:** bán hàng, thanh toán kết hợp nhiều hình thức, đơn lưu tạm, huỷ và tạo lại hoá đơn, khách nợ, hàng hoá, kho và giá vốn, sổ quỹ, báo cáo ba cấp, xuất Excel và in.
- **Bán khi mất mạng:** đơn lưu trên điện thoại và tự gửi khi có mạng.
- **Phòng trọ:** nhiều nhà trọ tách riêng, khách thuê, hợp đồng, tiền cọc, chốt điện nước, hoá đơn tháng, thu tiền, trả phòng, sổ quỹ, báo cáo.
- **Quản trị:** bốn vai trò, nhật ký, sao lưu tự động lên Cloudflare R2, tải và nạp bản sao lưu trong app.
- **Cài đặt:** máy Windows tại tiệm hoặc VPS, CPU x86-64 hoặc ARM.

### Cài mới hoặc nâng cấp

- Cài mới theo hướng dẫn trong [README](README.md).
- Đang chạy bản trước 1.0.0: phải chạy `migrate`. Chưa chạy thì nút nạp bản sao lưu không dùng được.

### Giới hạn đã biết

- Phần phòng trọ cần có mạng.
- Người biết tên đăng nhập của người khác có thể làm tài khoản đó bị khoá tạm 15 phút bằng cách nhập sai liên tục.
- Lưu tạm và thanh toán chưa được ghi vào nhật ký; thông tin người tạo, người thu vẫn có ở từng đơn.
- Đi từ màn tạo đơn sang Danh mục, Hàng hoá rồi quay lại thì mất tab danh mục đang chọn.
- `npm run dev` có thể chặn thao tác ghi với lỗi `ORIGIN_NOT_ALLOWED`; chỉ ảnh hưởng lúc lập trình.
- Chưa chạy thử với Cloudflare R2 thật và trên đủ loại điện thoại. Xem [biên bản nghiệm thu](docs/acceptance/acceptance-report.md).
