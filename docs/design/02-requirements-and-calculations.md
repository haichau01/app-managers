# Phần 2: Yêu cầu chức năng và quy tắc tính toán (mục 5–6)

[Mục lục](README.md) · Phần trước: [Tổng quan](01-overview-and-business-flows.md) · Phần sau: [Màn hình và giao diện](03-screens-and-ui.md)

---

## 5. Yêu cầu chức năng

**Mức ưu tiên:** P1 = phải có mới dùng được; P2 = nên có ở bản đầu; P3 = có thể bỏ khỏi bản đầu nếu thiếu thời gian.

**Khi thiếu thời gian:** bỏ P3 trước, rồi đến P2. Bỏ phần nào thì bỏ phần nghiệm thu tương ứng. Yêu cầu `[YC]` luôn là P1.

Mã NT01–NT32 trỏ tới danh sách nghiệm thu ở mục 5.9.

### 5.1 Tài khoản và phân quyền

| Mã | Yêu cầu | Nguồn | Ưu tiên | Tiêu chí nghiệm thu |
|---|---|---|---|---|
| F01 | Đăng nhập bằng tên đăng nhập và mật khẩu; đổi mật khẩu; đăng xuất | `[ĐX]` | P1 | Sai mật khẩu không vào được; thông báo không nói rõ sai tên hay sai mật khẩu |
| F02 | Phân quyền theo mục 2.2 | `[ĐX]` | P1 | Thu ngân không mở được màn cấm, kể cả khi gõ thẳng đường dẫn |

### 5.2 Danh mục và hàng hoá/dịch vụ

| Mã | Yêu cầu | Nguồn | Ưu tiên | Tiêu chí nghiệm thu |
|---|---|---|---|---|
| F03 | Tạo nhiều danh mục. Có sẵn: Rửa xe, Vá vỏ, Nước hoa, Phụ tùng, Nhớt, Mỡ, Nước mát, Dịch vụ khác | `[YC]` | P1 | Danh mục mới hiện ngay thành tab ở M03 |
| F04 | Đổi tên, sắp xếp, ẩn danh mục; xoá danh mục không còn hàng hoá (mục 4.12) | `[ĐX]` | Đổi tên: P1; sắp xếp, ẩn, xoá: P2 | Xoá danh mục còn hàng hoá bị chặn, có giải thích. Danh mục ẩn không hiện ở M03 nhưng vẫn có trong báo cáo |
| F05 | Nút **Thêm mới hàng hoá** trong mỗi danh mục, gồm tên, giá, giảm giá | `[YC]` | P1 | NT01 |
| F06 | Mã tự sinh (SP000001), đơn vị, ảnh, đang bán/ngừng bán. Xoá thì vào Thùng rác (mục 4.12): hoá đơn và báo cáo cũ giữ nguyên; còn tồn kho thì chưa xoá được | `[ĐX]`; xoá `[YC]` | P1; ảnh: P3 | Hàng hoá ngừng bán không hiện ở M03, vẫn có trong báo cáo cũ. Hàng đã xoá cũng vậy |
| F07 | Công tắc **Cho phép số lượng lẻ**, mặc định tắt; bật sẵn cho nhớt và nước kính | `[ĐX]` | P1 | Hàng hoá tắt công tắc: nhập 1,5 bị báo lỗi |
| F08 | Phụ thu công việc thêm, tính như một hàng hoá | `[YC]` | P1 | NT11 |
| | Cách làm: công tắc **Nhập giá khi bán**. Giá ở hàng hoá chỉ là gợi ý; giá thật nhập trong đơn. Mỗi lần bấm + tạo một dòng riêng | `[ĐX]` | P1 | NT11 |
| F09 | Mở quản lý danh mục và thêm hàng hoá ngay từ màn tạo đơn; lưu xong quay lại đúng đơn. Chỉ chủ tiệm thấy (B3) | `[YC]`; giới hạn quyền `[ĐX]` | P1 | Đơn đang có 2 dòng, thêm hàng hoá xong vẫn còn đủ 2 dòng |

**Quy tắc nhập hàng hoá:**

| Trường | Bắt buộc | Quy tắc |
|---|---|---|
| Tên | Có | 1–100 ký tự. Trùng tên trong cùng danh mục: cảnh báo, vẫn cho lưu |
| Danh mục | Có | Tự điền danh mục đang mở |
| Giá bán | Có | Số nguyên từ 0 đến 999.999.999 |
| Giảm giá mặc định | Không | VNĐ: từ 0 đến giá bán. %: từ 0 đến 100, tối đa 2 số lẻ. Mức giảm 0 (0đ hoặc 0%) coi như không giảm: lưu là không có giảm giá, dòng đơn cũng không ghi "Giảm 0đ" |
| Đơn vị | Không | Chọn gợi ý (lần, lít, cái, chai, bộ) hoặc tự gõ; tối đa 20 ký tự |
| Ảnh | Không | JPG hoặc PNG, tối đa 5 MB; app tự thu nhỏ |
| Cho phép số lượng lẻ | – | Mặc định tắt |
| Nhập giá khi bán | – | Mặc định tắt. Khi bật: ẩn giảm giá mặc định và xoá nó khi lưu |
| Giá vốn | Không | Từ 0, tối đa 4 số lẻ. Dấu chấm ngăn nghìn, dấu phẩy là số lẻ (8.5): "185.000" là 185 nghìn đồng; dấu chấm sai chỗ như "185.5" thì báo lỗi. Để trống là 0 |

### 5.3 Tạo đơn hàng

| Mã | Yêu cầu | Nguồn | Ưu tiên | Tiêu chí nghiệm thu |
|---|---|---|---|---|
| F10 | Nút **Tạo đơn hàng** nổi bật; menu có tab danh mục, tìm kiếm, tên, giá, nút + | `[YC]` | P1 | Tìm không dấu "nhot" ra "Nhớt" |
| F11 | Khi chọn hàng hoá, giảm giá hiện ra và chỉnh riêng cho đơn đó; theo VNĐ hoặc %; nhập giá mới thì tự tính mức giảm | `[YC]` | P1 | NT03 |
| F12 | Nhập số lượng lẻ như 5.5 hoặc 5,5; hiển thị 5,5 | `[YC]`; chi tiết `[ĐX]` | P1 | NT02 |
| F13 | Ghi chú từng dòng; giảm giá cả đơn (VNĐ hoặc %); biển số, tên, số điện thoại khách không bắt buộc | `[ĐX]` | P1 | Để trống tên khách thì hiện "Khách lẻ" |
| F14 | Lưu tạm, mở lại để thêm hàng hoặc thu tiền | `[ĐX]` | P1 | Mở lại trên điện thoại khác thấy đủ dòng và đúng giá cũ |
| F15 | Mã tự sinh, không trùng: DH cho đơn, HD cho hoá đơn | `[ĐX]`; tách 2 loại mã `[ĐX]` | P1 | Hai máy thanh toán cùng lúc ra hai mã HD khác nhau |

**Quy tắc ô số lượng** `[ĐX]`:

| Nhập | Hiểu là | Ghi chú |
|---|---|---|
| 5.5 hoặc 5,5 | 5,5 | Dấu chấm và phẩy đều là dấu thập phân |
| 1.000 | 1 | Không có dấu phân cách hàng nghìn; app hiện "1" để người dùng thấy ngay |
| 1.000,5 | Lỗi | "Số lượng chỉ có một dấu thập phân" |
| 0 hoặc −1 | Lỗi | "Số lượng phải lớn hơn 0" |
| 0,1234 | Lỗi | "Tối đa 3 chữ số sau dấu phẩy" |

- Nút −/+ thay đổi 1 đơn vị: 5,5 bấm − thành 4,5. Nếu kết quả không lớn hơn 0 thì nút − mờ đi; muốn bỏ dòng thì bấm Xoá dòng.
- Tối đa 9.999,999.
- Bấm + lần nữa ở M03 với hàng hoá đã có trong đơn: tăng số lượng dòng đó thêm 1. Riêng hàng hoá nhập giá khi bán luôn tạo dòng mới.

### 5.4 Thanh toán

| Mã | Yêu cầu | Nguồn | Ưu tiên | Tiêu chí nghiệm thu |
|---|---|---|---|---|
| F16 | Có tiền mặt và chuyển khoản | `[YC]` | P1 | Tiền vào đúng quỹ |
| F17 | Tự tạo thêm hình thức thanh toán và tài khoản nhận tiền; chuyển khoản có tài khoản mặc định | `[YC, cách hiểu tại Q1]`; mặc định `[ĐX]` | P1 | Tạo "Quẹt thẻ" gắn một tài khoản, dùng được ngay ở M06 |
| F18 | Thanh toán kết hợp, hiện số còn thiếu | `[ĐX]` | P1 | NT04 |
| F19 | Hiện tiền thối khi khách đưa dư tiền mặt; quỹ chỉ ghi số thực giữ. Không nhận chuyển khoản vượt số phải thu | `[ĐX]` | P1 | Đơn 90.000đ, khách đưa 100.000đ: thối 10.000đ, quỹ tăng 90.000đ |
| F20 | Bấm nhiều lần hoặc mạng chậm không tạo trùng | `[ĐX]` | P1 | Bấm Hoàn tất 5 lần liên tục: 1 hoá đơn, 1 bộ phiếu thu; NT14 |

### 5.5 Danh sách đơn hàng

| Mã | Yêu cầu | Nguồn | Ưu tiên | Tiêu chí nghiệm thu |
|---|---|---|---|---|
| F21 | Xem đơn trong ngày, tổng doanh thu và số đơn ở trên; chọn xem ngày bất kỳ; mới nhất trước | `[YC]` | P1 | NT05, NT08 |
| F22 | Tìm theo mã, biển số, khách; lọc theo trạng thái và hình thức | `[ĐX]` | P2 | Khi đang tìm hoặc lọc, tổng ghi rõ "Tổng theo bộ lọc" |
| F23 | Chi tiết đơn: hàng, tiền, khoản thanh toán, người tạo, lịch sử | `[ĐX]` | P1; lịch sử: P2 | Đơn mẫu hiện đúng số ở mục 6.2 |
| F24 | Huỷ đơn theo mục 4.4 | `[ĐX]` | P1 | NT09 |
| | Huỷ và tạo lại theo mục 4.4 | `[ĐX]` | P2 | NT13 |
| F54 | Xoá mọi phần nhập được vào Thùng rác, có bảng ảnh hưởng trước khi xoá; khôi phục trong 30 ngày, sau đó xoá hẳn (mục 4.4, 4.12) | `[YC]` | P2 | NT33 |

### 5.6 Sổ quỹ

| Mã | Yêu cầu | Nguồn | Ưu tiên | Tiêu chí nghiệm thu |
|---|---|---|---|---|
| F25 | 3 tab Tiền mặt / Ngân hàng / Tổng quỹ; chọn thời gian; đầu kỳ, tổng thu, tổng chi, cuối kỳ; chi tiết từng tài khoản | `[YC]` | P1 | NT07 |
| F26 | Đơn hoàn tất có tiền trả thì tự tạo phiếu thu; bấm vào mở hoá đơn | `[ĐX]` | P1 | Đơn trả 2 hình thức có 2 phiếu thu |
| F27 | Tạo phiếu thu/chi thủ công; huỷ phiếu kèm lý do; xoá theo mục 4.12 | `[ĐX]` | P1 | Phiếu huỷ vẫn hiện, gạch ngang, không cộng vào quỹ; NT19 |
| F28 | Nhập số dư ban đầu mỗi quỹ | `[YC]` (A4) | P1 | Số dư ban đầu không làm tăng doanh thu |
| | Chuyển tiền giữa hai quỹ | `[ĐX]` | P2 | Tổng quỹ không đổi sau khi chuyển; NT19 |
| F29 | Xuất báo cáo quỹ chi tiết: tiền mặt, tài khoản, tổng cả hai | `[YC]` | P1 | NT07 |
| F52 | Phiếu chi chọn **loại chi** từ danh sách; chủ tiệm tự thêm, đổi tên, ngừng dùng, xoá loại chi (mục 4.12) | `[YC]` | P1 | Thêm loại chi ngay lúc tạo phiếu; loại ngừng dùng không chọn được, phiếu cũ vẫn giữ tên |

### 5.7 Báo cáo, thời gian, xuất file

| Mã | Yêu cầu | Nguồn | Ưu tiên | Tiêu chí nghiệm thu |
|---|---|---|---|---|
| F30 | Báo cáo theo danh mục; bấm danh mục ra hàng hoá | `[YC]` | P1 | NT05, NT06 |
| F31 | Báo cáo theo hàng hoá, mở được trực tiếp; bấm hàng hoá ra hoá đơn | `[YC]` | P1 | NT05, NT06 |
| F32 | Hoá đơn chứa một hàng hoá; chỉ tính phần tiền của hàng hoá đó | `[YC]`; cách tính `[ĐX]` | P1 | NT06 |
| F53 | Báo cáo khoản chi theo loại chi và theo danh mục hàng nhập, xuất Excel và in | `[YC]`; cách tính `[ĐX]` | P1 | NT32 |
| NT33 | Ví dụ mục 6.7: xoá rồi khôi phục hai lần, mọi con số đúng bảng. Hai máy cùng xoá: kho chỉ cộng một lần. Gửi lại lần thanh toán của hoá đơn đang ở Thùng rác: không có hoá đơn mới. Bảng ảnh hưởng đúng bằng số thay đổi thật của từng quỹ, doanh thu, nợ, tồn; dữ liệu đổi sau khi xem bảng thì chưa xoá. Quá 30 ngày: dữ liệu mất khỏi cơ sở dữ liệu, bản sao lưu cũ không đưa trở lại |
| | Bấm hoá đơn mở chi tiết; giữ thời gian, hiện đường dẫn; bấm tiêu đề cột để sắp xếp | `[ĐX]` | P1; sắp xếp: P2 | NT06 |
| F33 | Xuất báo cáo doanh thu ra Excel và PDF | `[ĐX]` | P2 | Số liệu khớp màn hình cùng bộ lọc |
| | In báo cáo trên máy tính | `[ĐX]` | P2 | In khổ A4 dọc không mất cột |
| F34 | Chọn nhanh thời gian; tuỳ chỉnh một ngày hoặc từ ngày đến ngày | `[ĐX]`; chọn ngày bất kỳ `[YC]` | Hôm nay, Tuỳ chỉnh: P1; mục nhanh khác: P2 | NT08 |

### 5.8 Chung

| Mã | Yêu cầu | Nguồn | Ưu tiên | Tiêu chí nghiệm thu |
|---|---|---|---|---|
| F35 | Tổng quan: doanh thu, số đơn, giá trị đơn trung bình, nút Tạo đơn, đơn đang chờ | `[ĐX]` | P2; biểu đồ: P3 | Số liệu hôm nay khớp M08 |
| F36 | Nhật ký: ai làm gì, lúc nào. Chỉ cấp cao nhất xem `[YC]` | `[ĐX]` | Ghi nhật ký: P1; màn xem ở M20: P2 | Huỷ đơn, đổi giá, sửa số dư ban đầu đều có dòng nhật ký |
| F37 | Cài đặt tên tiệm; thêm, khoá người dùng; đặt lại mật khẩu | `[ĐX]` | P1 | Người bị khoá bị đăng xuất và không vào lại được |
| F38 | Mất mạng: báo rõ, giữ đơn đang nhập trên máy | `[ĐX]` | P1 | Tắt mạng, mở lại app: đơn đang nhập vẫn còn |

### 5.9 Danh sách nghiệm thu

| Mã | Tiêu chí |
|---|---|
| NT01 | Tạo danh mục, thêm hàng hoá có tên, giá, giảm giá; hàng hoá xuất hiện ngay ở màn tạo đơn |
| NT02 | Nhập 5.5 hoặc 5,5 lít đều hiểu là năm lít rưỡi và tính đúng tiền |
| NT03 | Chỉnh giảm giá trong đơn không làm đổi giá gốc của hàng hoá |
| NT04 | Đơn mẫu ở mục 6.2 ra đúng toàn bộ con số, kể cả khi trả bằng hai hình thức |
| NT05 | Tổng ở đầu danh sách hoá đơn (không tìm, không lọc thêm) khớp báo cáo theo danh mục và theo hàng hoá cùng thời gian |
| NT06 | Đi được danh mục → hàng hoá → hoá đơn → chi tiết; không mất bộ lọc thời gian; tổng các cấp khớp nhau |
| NT07 | Cuối kỳ tiền mặt + cuối kỳ tài khoản = cuối kỳ tổng quỹ; file xuất khớp màn hình |
| NT08 | Chọn một ngày trong quá khứ thì danh sách và tổng số đều đổi theo |
| NT09 | Huỷ hoá đơn làm doanh thu và quỹ thay đổi đúng quy tắc 12 và ví dụ 6.4 |
| NT10 | Đổi tên, giá hoặc danh mục của hàng hoá không làm thay đổi báo cáo của các kỳ trước khi đổi |
| NT11 `[ĐX]` | Thêm "Công việc phát sinh" 2 lần với giá 50.000đ và 30.000đ: đơn có 2 dòng riêng, tổng 80.000đ; giá gợi ý của hàng hoá không đổi |
| NT12 `[ĐX]` | Tiền mặt và tài khoản của ví dụ 6.3 ra đúng con số sau khi chuyển quỹ |
| NT13 `[ĐX]` | Huỷ và tạo lại đơn mẫu: hoá đơn cũ Đã huỷ; đơn lưu tạm mới đủ 2 dòng, đúng giá và giảm giá. Thanh toán lại cùng ngày, cùng hình thức: doanh thu ngày vẫn là 1.500.000đ, cuối kỳ từng quỹ không đổi |
| NT14 `[ĐX]` | Hai máy mở cùng một đơn lưu tạm và cùng bấm Hoàn tất: đúng 1 hoá đơn, 1 bộ phiếu thu; máy còn lại báo "Đơn đã được thu tiền trên máy khác", không hiện Thanh toán thành công |
| NT15 | Danh mục cha có danh mục con: doanh thu cha = bán trực tiếp ở cha + các con; dòng tổng không cộng con hai lần. Chuyển con sang cha khác không đổi báo cáo kỳ trước |
| NT16 | Ví dụ nợ ở mục 6.5 ra đúng doanh thu, quỹ và số nợ, kể cả sau khi huỷ hoá đơn |
| NT17 `[ĐX]` | Thu ngân không ghi nợ được cho khách chưa bật "Cho phép nợ", kể cả khi gửi thẳng yêu cầu tới máy chủ |
| NT18 | Ví dụ kho ở mục 6.6 ra đúng tồn, giá vốn và lợi nhuận gộp |
| NT19 `[ĐX]` | Bấm Thu nợ, Lưu phiếu kho hoặc Lưu phiếu thu/chi/chuyển quỹ nhiều lần, hoặc gửi lại do mạng chậm, chỉ ghi một lần; không thu nợ quá số còn nợ. Gửi lại cùng mã nhưng đã sửa số tiền: bị từ chối, app cho xem phiếu đã ghi (N31) |
| NT20 `[ĐX]` | Thu ngân không nhận được giá vốn và lợi nhuận trong bất kỳ dữ liệu nào máy chủ gửi về |
| NT21 `[ĐX]` | Tắt máy chủ, đóng và mở lại app, bán 3 đơn, bật máy chủ: đúng 3 hoá đơn, đúng giờ bán, doanh thu và quỹ khớp; đồng bộ lại lần nữa không tăng thêm |
| NT22 `[ĐX]` | Hai máy ngoại tuyến cùng thu một đơn lưu tạm: máy đồng bộ trước thành hoá đơn, đơn kia vào Đơn chờ xử lý, chưa tính doanh thu và quỹ |
| NT23 `[ĐX]` | Điện thoại đặt sai giờ 3 tiếng trước lần kết nối gần nhất: giờ bán sau đồng bộ lệch không quá 1 phút |
| NT24 `[ĐX]` | Gửi đơn có ghi nợ rồi ngắt kết nối quá 15 giây: app báo Chờ xác nhận, không báo thành công. Có kết nối lại: đúng 1 hoá đơn, 1 lần ghi nợ, dù lần gửi đầu đã tới máy chủ hay chưa |
| NT25 `[ĐX]` | Khoá thu ngân còn 2 đơn chờ trên điện thoại: chủ tiệm gửi hộ được, cả 2 vào Chờ xử lý và chưa tính doanh thu. Ghi một đơn thực giữ 95.000đ, máy chủ tính 90.000đ: doanh thu 90.000đ, thu khác 5.000đ, quỹ tăng 95.000đ. Gửi lại lần nữa không tăng thêm |
| NT26 `[ĐX]` | Bán 2 lít khi chưa theo dõi kho, bật theo dõi, nhập tồn ban đầu 10 lít, rồi huỷ hoá đơn cũ: tồn vẫn 10 lít |
| NT27 | Cấp cao nhất tải được bản sao lưu đã mã hoá trong lúc máy khác vẫn thu tiền được. Chủ tiệm, thu ngân, quản lý khu gửi thẳng yêu cầu tải hoặc nạp tới máy chủ đều bị từ chối |
| NT28 | Nạp file vào máy chủ trống, và nạp file mới hơn vào hệ thống bị lùi về dữ liệu cũ: cả hai lần số hoá đơn, doanh thu, số dư từng quỹ, công nợ, tồn, giá vốn, phòng trọ và ảnh CCCD khớp lúc tải. Đơn tạo sau khi nạp có mã nối tiếp, không trùng |
| NT29 | File cũ hơn, rẽ nhánh, tiệm khác, khác phiên bản, sai mật khẩu, hỏng hoặc thiếu đuôi: không nạp, nói đúng lý do, dữ liệu không đổi. Chỉ đăng nhập thêm sau khi khôi phục thì không bị coi là rẽ nhánh |
| NT30 `[ĐX]` | Ngắt máy chủ giữa lúc nạp: mở lại thì dữ liệu như trước khi nạp |
| NT31 | File rửa xe không có dữ liệu nhà trọ và ngược lại. Nạp một phần thì mọi bản ghi của phần kia không đổi. Phần kia có dữ liệu mới không làm phần này bị coi là rẽ nhánh. Nạp lần lượt hai file vào máy chủ trống, theo cả hai thứ tự, đều đủ dữ liệu. File cả hai nạp được cả hai hoặc chỉ một phần; nạp cả hai mà một phần lỗi giữa chừng thì không phần nào đổi; một phần rẽ nhánh thì phần kia vẫn nạp được |
| NT32 | Tổng khoản chi + tiền hoàn khách = tổng chi của Tổng quỹ cùng kỳ. File xuất khớp màn hình. Phiếu đã huỷ, chuyển quỹ và phiếu nhập không trả từ quỹ không có trong báo cáo |

### 5.10 Danh mục con, công nợ, kho

Chủ tiệm xác nhận cần ở Q4, Q7, Q8. Phần chi tiết cách làm là `[ĐX]`.

| Mã | Yêu cầu | Nguồn | Ưu tiên | Tiêu chí nghiệm thu |
|---|---|---|---|---|
| F39 | Danh mục con, tối đa 2 cấp. Hàng hoá đặt ở danh mục cha hoặc con đều được | `[YC]`; 2 cấp `[ĐX]` | P1 | NT15 |
| F40 | Danh sách khách hàng: thêm, sửa tên, số điện thoại, biển số, cho phép nợ | `[ĐX]` để phục vụ F41 | P1 | Tìm được khách theo tên, số điện thoại hoặc biển số. Sửa khách không đổi thông tin trên đơn cũ |
| F41 | Ghi nợ một phần hoặc toàn bộ hoá đơn | `[YC]` | P1 | NT16, NT17 |
| F42 | Thu nợ nhiều lần; huỷ phiếu thu nợ kèm lý do | `[YC]` | P1 | NT16, NT19 |
| F43 | Báo cáo công nợ theo khách, xuất Excel và PDF | `[ĐX]` | P2 | Tổng nợ = tổng số còn nợ của mọi hoá đơn |
| F44 | Theo dõi tồn kho; bán thì trừ, huỷ thì cộng lại; xem lịch sử nhập xuất | `[YC]` | P1 | NT18, NT26 |
| F45 | Phiếu nhập hàng, tự tạo phiếu chi nếu chọn quỹ | `[YC]`; phiếu chi `[ĐX]` | P1 | NT18, NT19 |
| F46 | Tồn ban đầu và kiểm kho | `[YC]` | P1 | Đếm thực tế 24 lít, sổ 24,5 lít: ghi chênh lệch −0,5. Hàng theo dõi kho đã bán 2 lít khi chưa nhập tồn ban đầu: vẫn nhập được, tồn sau đó bằng số đếm |
| F47 | Giá vốn và lợi nhuận gộp trong báo cáo 3 cấp | `[YC]` | P1 | NT18, NT20 |

### 5.11 Bán khi mất mạng

| Mã | Yêu cầu | Nguồn | Ưu tiên | Tiêu chí nghiệm thu |
|---|---|---|---|---|
| F48 | Bán và thu đủ tiền khi không tới được máy chủ, tự đồng bộ sau, theo mục 4.10 | `[YC]` (Q13); cách làm `[ĐX]` | P1 | NT21, NT23, NT24 |
| F49 | Màn chờ đồng bộ, gửi hộ và xử lý đơn bị vướng | `[ĐX]` | P1 | NT22, NT25 |

### 5.12 Tải và nạp bản sao lưu

| Mã | Yêu cầu | Nguồn | Ưu tiên | Tiêu chí nghiệm thu |
|---|---|---|---|---|
| F50 | Cấp cao nhất tải bản sao lưu về máy, bất kỳ lúc nào, **cả hai phần hoặc riêng rửa xe, nhà trọ**; nhắc riêng từng phần khi quá 7 ngày chưa tải | `[YC]`; nhắc và mã hoá `[ĐX]` | P1 | NT27, NT31 |
| F51 | Cấp cao nhất nạp bản sao lưu, cả hai phần hoặc từng phần, bằng nút trong app; app so thời gian, chỉ thêm và cập nhật phần hợp lệ, theo mục 4.11. Máy chủ trống thì nạp bằng lệnh | `[YC]`; quy tắc so `[ĐX]` | P1 | NT28, NT29, NT30, NT31 |

---

## 6. Quy tắc tính toán và ví dụ số `[ĐX]`

### 6.1 Quy tắc

Dùng thống nhất ở mọi màn hình và file xuất. Máy chủ luôn tính lại, không lấy số tiền do điện thoại gửi lên. Đơn ngoại tuyến: đơn giá và mức giảm lấy theo bản trên máy lúc bán, các phép tính vẫn do máy chủ tính lại. **Làm tròn** nghĩa là đến 1 đồng; từ 0,5 trở lên thì làm tròn lên.

**Tiền của đơn:**

1. Giảm giá dòng tính trên **một đơn vị**. Giá mới = đơn giá − mức giảm. Giảm theo % thì làm tròn giá mới.
   - Giá mới từ 0 đến đơn giá, không được cao hơn đơn giá.
   - Nếu người dùng nhập giá mới, giá mới là chuẩn; phần trăm hiển thị làm tròn 2 số lẻ. Ví dụ 100.000đ còn 66.667đ hiện "≈33,33%".
   - Hàng hoá **nhập giá khi bán**: giá nhập trong đơn là đơn giá của dòng, rồi áp dụng các quy tắc như thường.
2. Giá trị niêm yết của dòng = làm tròn(số lượng × đơn giá).
3. Thành tiền dòng = làm tròn(số lượng × giá mới).
4. Khách phải trả = tổng thành tiền − giảm giá cả đơn; không được âm.
   - Giảm cả đơn theo %: làm tròn(tổng thành tiền × %); tự tính lại khi giỏ hàng đổi.
   - Giảm cả đơn theo VNĐ: giữ nguyên khi giỏ hàng đổi; nếu vượt tổng thành tiền thì báo lỗi, chưa cho thanh toán.
5. Giảm giá cả đơn chia cho các dòng theo tỷ lệ thành tiền, mỗi phần làm tròn. Phần lệch (cộng hoặc trừ) chia **từng 1đ**, mỗi dòng một lượt, từ dòng có thành tiền lớn nhất xuống; bằng nhau thì dòng đứng trước trước. Bỏ qua dòng mà sau khi chỉnh phần được chia nhỏ hơn 0 hoặc lớn hơn thành tiền; hết lượt mà còn lệch thì quay lại từ đầu.
   - Tổng thành tiền bằng 0: mọi phần được chia bằng 0, không thực hiện phép chia.
6. Doanh thu thuần của dòng = thành tiền − phần giảm giá đơn được chia.
7. Chênh lệch = giá trị niêm yết − doanh thu thuần.

**Doanh thu:**

8. Doanh thu ghi đủ vào thời điểm đơn **hoàn tất**, kể cả phần khách còn nợ. Đơn ngoại tuyến ghi theo giờ bán (mục 4.10), nên báo cáo ngày cũ có thể tăng sau khi đồng bộ. Đơn lưu tạm và đơn đã huỷ không tính.
9. Cuối kỳ = đầu kỳ + tổng thu − tổng chi. Tổng quỹ = tiền mặt + tất cả tài khoản.
10. **Doanh thu khác tổng thu quỹ.** Phiếu thu khác, số dư ban đầu và **thu nợ** không phải doanh thu.
11. Dòng hàng lưu lại tên, danh mục, đơn giá và mức giảm. Giá lấy lúc thêm vào đơn (B9); tên, danh mục, danh mục cha và giá vốn lấy lúc hoàn tất.
12. Huỷ hoá đơn: bắt buộc lý do; giữ đơn để tra cứu; loại khỏi doanh thu ngày bán; tạo phiếu chi hoàn tiền vào ngày huỷ ở đúng quỹ đã nhận; không xoá phiếu thu cũ.
    - Huỷ và tạo lại: đơn mới là một đơn riêng, doanh thu theo quy tắc 8, tức là ngày thanh toán lại.

**Thanh toán:**

13. Tổng các khoản không phải tiền mặt không được vượt số phải trả. Nếu chúng đã đủ thì không nhập thêm tiền mặt.
14. Khách trả thừa: tiền thối = tiền mặt khách đưa + các khoản khác − số phải trả. Trả thiếu: tiền thối bằng 0, phần thiếu phải ghi nợ mới hoàn tất được. Tiền mặt ghi vào quỹ = tiền khách đưa − tiền thối.
15. Đơn phải trả 0đ: hoàn tất được, không có khoản thanh toán và phiếu thu; vẫn đếm là 1 hoá đơn.

**Quỹ:**

16. Đầu kỳ = số dư ban đầu + mọi khoản thu − mọi khoản chi trước thời điểm bắt đầu kỳ.
    - Số dư ban đầu luôn nằm trong **đầu kỳ**, không nằm trong tổng thu. Kỳ có chứa ngày bắt đầu của một quỹ thì màn hình ghi chú rõ điều này.
    - Kỳ kết thúc trước ngày bắt đầu của quỹ: quỹ đó tính là 0.
17. Chuyển quỹ:

| Nơi xem | Tiền mặt ↔ tài khoản | Tài khoản A → tài khoản B |
|---|---|---|
| Tab Tiền mặt | Tính vào thu hoặc chi | Không liên quan |
| Chi tiết từng tài khoản | Tính vào thu hoặc chi | A tính chi, B tính thu |
| Tab Ngân hàng | Tính vào thu hoặc chi | Không tính |
| Tab Tổng quỹ | Không tính | Không tính |

   Vì vậy **tổng thu của hai tab có thể lớn hơn tổng thu của Tổng quỹ**. Điều này đúng; chỉ đầu kỳ và cuối kỳ luôn cộng khớp.

18. Phiếu thủ công đã huỷ bị loại khỏi quỹ ở **ngày của phiếu đó**, vì thực tế tiền không di chuyển. Khác với huỷ hoá đơn, nơi tiền được hoàn thật vào ngày huỷ. Huỷ phiếu chuyển quỹ thì huỷ cả hai đầu.

**Tổng quan và báo cáo:**

19. Giá trị đơn trung bình = doanh thu thuần ÷ số hoá đơn, làm tròn. Không có hoá đơn thì hiện 0đ.
20. SL bán ở dòng tổng là phép cộng đơn thuần, kể cả khác đơn vị (1 lần + 5,5 lít = 6,5), giống báo cáo tham chiếu. Áp dụng cho file xuất và thẻ tổng M17; thẻ tổng M15, M16 trên màn không hiện SL.
21. Gộp báo cáo theo mã danh mục và mã hàng hoá đã lưu trong dòng hàng. Tên hiển thị là tên ở lần bán cuối trong kỳ (B8).
22. Khoản chi trong kỳ, tính theo thời gian của phiếu, gồm:
    - Phiếu chi tay, gộp theo **loại chi**. Phiếu không có loại chi (tạo trước khi có F52, hoặc từ bản app cũ) vào dòng "Chưa phân loại".
    - Phiếu chi tự tạo từ phiếu nhập hàng, chia theo **danh mục cha hiện tại** của từng dòng hàng, ghi "Nhập hàng: Nhớt".
    - Không gồm phiếu đã huỷ, chuyển quỹ, hoàn tiền khách, và phiếu nhập không trả tiền từ quỹ.

**Xoá hoá đơn (F54):**

23. Hoá đơn trong Thùng rác không tính ở đâu, như chưa từng bán:
    - Doanh thu, báo cáo của **ngày bán** giảm.
    - Mọi phiếu quỹ của hoá đơn (bán hàng, thu nợ, thu dư, hoàn tiền) ra khỏi quỹ ở **ngày của từng phiếu**. Khác quy tắc 12: không ghi thêm phiếu nào.
    - Phần nợ của hoá đơn mất theo.
    - Hoá đơn đang hiệu lực: cộng lại kho như mục 6.6 quy tắc 4. Đã huỷ: kho đã cộng lúc huỷ, không đổi.
    - Khôi phục: doanh thu, phiếu, nợ trở lại ngày cũ; kho trừ lại đúng phần đã cộng lúc xoá, theo giá vốn hiện có.

### 6.2 Ví dụ 1: đơn mẫu

Giảm giá cả đơn 75.000đ. Giá nhớt chỉ để minh hoạ. "Trọn gói 7" trong dữ liệu mẫu chính là "Trọn gói 7 chỗ" trong yêu cầu.

| Dòng | SL | Đơn giá | Giảm | Giá mới | Niêm yết | Thành tiền | Giảm đơn được chia | Doanh thu thuần | Chênh lệch |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Trọn gói 7 | 1 | 100.000 | 10% | 90.000 | 100.000 | 90.000 | 4.286 | 85.714 | 14.286 |
| Nhớt (lít) | 5,5 | 280.000 | 10.000đ | 270.000 | 1.540.000 | 1.485.000 | 70.714 | 1.414.286 | 125.714 |
| **Tổng** | **6,5** | | | | **1.640.000** | **1.575.000** | **75.000** | **1.500.000** | **140.000** |

Cách chia 75.000đ: 75.000 × 90.000 ÷ 1.575.000 = 4.285,71 → 4.286; 75.000 × 1.485.000 ÷ 1.575.000 = 70.714,29 → 70.714. Tổng đúng 75.000, không có phần lệch.

Khách trả 500.000đ tiền mặt và 1.000.000đ chuyển khoản: quỹ tiền mặt +500.000đ, tài khoản +1.000.000đ, doanh thu +1.500.000đ.

**Ví dụ có phần lệch:** 3 dòng, mỗi dòng 100.000đ, giảm cả đơn 10.000đ. Mỗi dòng được chia 3.333đ, tổng 9.999đ, còn lệch 1đ. Dòng đầu nhận thêm 1đ thành 3.334đ.

**Ví dụ lệch nhiều đồng:** 5 dòng, mỗi dòng 100.000đ, giảm cả đơn 3đ. Mỗi dòng được chia 1đ (làm tròn từ 0,6), tổng 5đ, lệch −2đ. Hai dòng đầu bớt 1đ: 0, 0, 1, 1, 1.

### 6.3 Ví dụ 2: sổ quỹ một ngày

Số dư ban đầu: tiền mặt 2.000.000đ, tài khoản 5.000.000đ. Trong ngày 01/12/2026: bán đơn mẫu; chi tiền điện 300.000đ tiền mặt; nộp 400.000đ tiền mặt vào tài khoản.

| | Đầu kỳ | Tổng thu | Tổng chi | Cuối kỳ |
|---|---:|---:|---:|---:|
| Tiền mặt | 2.000.000 | 500.000 | 700.000 | 1.800.000 |
| Ngân hàng | 5.000.000 | 1.400.000 | 0 | 6.400.000 |
| **Tổng quỹ** | **7.000.000** | **1.500.000** | **300.000** | **8.200.000** |

Doanh thu trong ngày là 1.500.000đ. Khoản nộp 400.000đ không làm đổi tổng quỹ.

### 6.4 Ví dụ 3: huỷ hoá đơn

Đơn mẫu bán ngày 01/12/2026, chủ tiệm huỷ ngày 02/12/2026.

| | Trước khi huỷ | Sau khi huỷ |
|---|---:|---:|
| Doanh thu ngày 01/12 | 1.500.000 | 0 |
| Doanh thu ngày 02/12 | 0 | 0 |
| Cuối ngày 01/12, tổng quỹ | 8.200.000 | 8.200.000 (không đổi) |
| Phiếu chi ngày 02/12, tiền mặt | – | 500.000 |
| Phiếu chi ngày 02/12, tài khoản | – | 1.000.000 |
| Cuối ngày 02/12, tổng quỹ | 8.200.000 | 6.700.000 |

Lưu ý: báo cáo doanh thu ngày 01/12 xuất trước khi huỷ sẽ khác báo cáo xuất sau khi huỷ. Thời điểm lập ghi trên file giúp phân biệt.

### 6.5 Công nợ

1. Còn nợ của hoá đơn = phải trả − đã trả lúc bán − đã thu nợ (phiếu có hiệu lực). Hoá đơn đã huỷ: còn nợ bằng 0.
2. Nợ của khách = tổng còn nợ các hoá đơn của khách.
3. Một phiếu thu nợ có một hình thức, một quỹ; số tiền lớn hơn 0 và không vượt nợ của khách (hoặc của hoá đơn được chọn). Tiền mặt khách đưa dư thì hiện tiền thối, chỉ ghi số thực giữ.
4. Huỷ phiếu thu nợ nhập sai: loại khỏi quỹ ở ngày của phiếu (như quy tắc 18), nợ tăng lại. Không huỷ được nếu phiếu đã trừ vào một hoá đơn đã huỷ.
5. Huỷ hoá đơn: hoàn tiền lúc bán và phần tiền thu nợ đã trừ vào hoá đơn đó, tạo phiếu chi ngày huỷ ở đúng từng quỹ.

**Ví dụ** với đơn mẫu 1.500.000đ, khách trả trước 500.000đ tiền mặt:

| Ngày | Việc | Doanh thu của ngày | Tiền mặt | Tài khoản | Còn nợ |
|---|---|---:|---:|---:|---:|
| 01/12 | Bán, ghi nợ 1.000.000đ | 1.500.000 | +500.000 | 0 | 1.000.000 |
| 03/12 | Thu nợ 600.000đ chuyển khoản | 0 | 0 | +600.000 | 400.000 |
| 04/12 | Huỷ hoá đơn | 0; ngày 01/12 về 0 | −500.000 | −600.000 | 0 |

### 6.6 Kho và giá vốn

1. Giá vốn dùng cách **bình quân**: sau mỗi lần nhập, giá vốn mới = (tồn cũ × giá vốn cũ + số lượng nhập × giá nhập) ÷ (tồn cũ + số lượng nhập), giữ 4 số lẻ. Tồn cũ bằng 0 hoặc âm thì giá vốn mới = giá nhập.
2. Giá vốn của dòng bán = làm tròn(số lượng × giá vốn lúc hoàn tất). Nhập hàng sau đó **không** đổi giá vốn của đơn cũ.
3. Lợi nhuận gộp = doanh thu thuần − giá vốn. Dịch vụ và hàng không theo dõi kho dùng giá vốn chủ tiệm tự nhập, để trống là 0. Hàng theo dõi kho có giá vốn 0 thì báo cáo ghi "Chưa có giá vốn".
4. Huỷ hoá đơn: cộng lại kho theo giá vốn đã lưu của dòng, tính bình quân như một lần nhập.
   - Chỉ cộng lại đúng số lượng trong biến động `BAN` **của chính hoá đơn đó**. Dòng bán lúc chưa theo dõi kho không có biến động này nên không đổi kho.
   - Hàng đang tắt theo dõi lúc huỷ: không cộng kho.
   - Biến động bán ghi trước lần bật theo dõi gần nhất: không cộng kho, như NT26. Tồn của lần theo dõi mới bắt đầu từ phiếu tồn ban đầu.
5. Không đủ tồn: cảnh báo, vẫn cho bán; tồn được phép âm. Giá vốn của phần bán âm là giá vốn hiện có, không tính lại về sau.
6. Kiểm kho: chênh lệch = thực tế − sổ, không đổi giá vốn một đơn vị, không ảnh hưởng doanh thu và lợi nhuận gộp.
7. Phiếu kho dùng giờ máy chủ, không ghi lùi ngày. Huỷ phiếu nhập: trừ số lượng đã nhập; giá vốn = (tồn × giá vốn − số lượng huỷ × giá nhập) ÷ tồn còn lại. Tồn còn lại không dương hoặc kết quả âm thì giữ giá vốn hiện tại. Phiếu chi đi kèm bị huỷ theo quy tắc 18. Hàng đang tắt theo dõi, hoặc phiếu nhập ghi trước lần bật theo dõi gần nhất: không đổi kho, vẫn huỷ phiếu chi đi kèm.
8. `[ĐX]` (N29) **Tồn ban đầu** là số đếm thực tế lúc nhập phiếu, kể cả khi đã lỡ bán trước đó. Biến động = số đếm − tồn sổ; giá vốn một đơn vị = giá nhập vào phiếu. Đơn đã bán giữ giá vốn cũ.
   - Mỗi lần bật theo dõi chỉ nhập một lần, và chỉ khi chưa có phiếu nhập hàng còn hiệu lực từ lúc bật. Sau đó dùng phiếu kiểm kho.
   - Ví dụ: bật theo dõi, bán 2 lít (tồn −2), đếm còn 10 lít, giá 200.000đ. Biến động +12, tồn 10, giá vốn 200.000đ.

**Ví dụ với Nhớt (lít):**

| Việc | Tồn | Giá vốn một lít | Ghi chú |
|---|---:|---:|---|
| Tồn ban đầu 10 lít | 10 | 200.000 | |
| Nhập 20 lít, giá 215.000đ | 30 | 210.000 | (2.000.000 + 4.300.000) ÷ 30 |
| Bán 5,5 lít trong đơn mẫu | 24,5 | 210.000 | Giá vốn dòng 1.155.000; lợi nhuận gộp 1.414.286 − 1.155.000 = **259.286** |
| Huỷ đơn mẫu | 30 | 210.000 | |

### 6.7 Ví dụ: xoá hoá đơn

Đơn mẫu có ghi nợ như bảng ở mục 6.5, chưa huỷ. Quản trị xoá ngày 04/12.

| Ngày | Số liệu | Trước khi xoá | Sau khi xoá |
|---|---|---:|---:|
| 01/12 | Doanh thu | 1.500.000 | 0 |
| 01/12 | Thu tiền mặt | 500.000 | 0 |
| 03/12 | Thu tài khoản | 600.000 | 0 |
| 04/12 | Chi hoàn tiền | 0 | 0 |
| 04/12 | Khách còn nợ | 400.000 | 0 |
| 04/12 | Tồn nhớt | 24,5 | 30 |

Khôi phục thì mọi số trở về cột "Trước khi xoá".
