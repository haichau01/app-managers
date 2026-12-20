# Biên bản nghiệm thu

| | |
|---|---|
| Sản phẩm | App quản lý rửa xe và phòng trọ |
| Phiên bản | 1.0.0 (thẻ Git `v1.0.0`) |
| Ngày kiểm thử | 20/12/2026 |
| Trạng thái | **Chờ nghiệm thu.** Test tự động đã đạt, phần thử thực tế chưa làm xong |

## 1. Kiểm thử tự động

| Phần | Kết quả ngày 20/12/2026 |
|---|---|
| Test backend, gồm test với PostgreSQL 17 thật | 1027 test, đạt cả 1027 |
| Test giao diện | 677 test, đạt cả 677 |
| Kiểm tra quy tắc code, định dạng, build giao diện | Đạt |

Cách chạy lại: [chạy thử và phát triển](../guides/development.md#6-kiểm-tra-trước-khi-giao-code).

## 2. Tiêu chí nghiệm thu

Nội dung đầy đủ ở [mục 5.9](../design/02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) và [mục 17.4](../design/07-rental.md#174-yêu-cầu-chức-năng). "Test tự động đạt" nghĩa là phần tính toán và xử lý ở máy chủ của tiêu chí đó đã qua test, **không** có nghĩa là đã thử trên điện thoại thật. Cột "Người nhận" để người nghiệm thu tự thử rồi đánh dấu.

### Rửa xe và phần chung

| Mã | Tiêu chí | Kết quả kiểm thử | Test chính | Người nhận |
|---|---|---|---|:---:|
| NT01 | Tạo danh mục, thêm hàng hoá có tên, giá, giảm giá | Test tự động đạt | `ProductEndpointsTests` | ☐ |
| NT02 | Nhập 5.5 hoặc 5,5 lít đều hiểu là năm lít rưỡi và tính đúng tiền | Test tự động đạt | `OrderPricingTests` | ☐ |
| NT03 | Chỉnh giảm giá trong đơn không làm đổi giá gốc của hàng hoá | Test tự động đạt | `DraftOrderEndpointsTests` | ☐ |
| NT04 | Đơn mẫu ở mục 6.2 ra đúng toàn bộ con số, kể cả khi trả bằng hai hình thức | Test tự động đạt | `CheckoutEndpointsTests` | ☐ |
| NT05 | Tổng ở đầu danh sách hoá đơn (không tìm, không lọc thêm) khớp báo cáo theo danh mục và theo hàng hoá cùng thời gian | Test tự động đạt | `ReportEndpointsTests` | ☐ |
| NT06 | Đi được danh mục → hàng hoá → hoá đơn → chi tiết | Test tự động đạt | `ReportEndpointsTests` | ☐ |
| NT07 | Cuối kỳ tiền mặt + cuối kỳ tài khoản = cuối kỳ tổng quỹ | Test tự động đạt | `FundBalanceEndpointsTests`, `ExportEndpointsTests` | ☐ |
| NT08 | Chọn một ngày trong quá khứ thì danh sách và tổng số đều đổi theo | Test tự động đạt | `OrderListEndpointsTests` | ☐ |
| NT09 | Huỷ hoá đơn làm doanh thu và quỹ thay đổi đúng quy tắc 12 và ví dụ 6.4 | Test tự động đạt | `CancelInvoiceEndpointsTests` | ☐ |
| NT10 | Đổi tên, giá hoặc danh mục của hàng hoá không làm thay đổi báo cáo của các kỳ trước khi đổi | Test tự động đạt | `ReportEndpointsTests` | ☐ |
| NT11 | Thêm "Công việc phát sinh" 2 lần với giá 50.000đ và 30.000đ: đơn có 2 dòng riêng, tổng 80.000đ | Test tự động đạt | `DraftOrderEndpointsTests` | ☐ |
| NT12 | Tiền mặt và tài khoản của ví dụ 6.3 ra đúng con số sau khi chuyển quỹ | Test tự động đạt | `ManualFundEntryEndpointsTests` | ☐ |
| NT13 | Huỷ và tạo lại đơn mẫu: hoá đơn cũ Đã huỷ | Test tự động đạt | `CancelInvoiceEndpointsTests` | ☐ |
| NT14 | Hai máy mở cùng một đơn lưu tạm và cùng bấm Hoàn tất: đúng 1 hoá đơn, 1 bộ phiếu thu | Test tự động đạt | `CheckoutEndpointsTests` | ☐ |
| NT15 | Danh mục cha có danh mục con: doanh thu cha = bán trực tiếp ở cha + các con | Test tự động đạt | `CategoryReportBuilderTests` | ☐ |
| NT16 | Ví dụ nợ ở mục 6.5 ra đúng doanh thu, quỹ và số nợ, kể cả sau khi huỷ hoá đơn | Test tự động đạt | `DebtCollectionEndpointsTests` | ☐ |
| NT17 | Thu ngân không ghi nợ được cho khách chưa bật "Cho phép nợ", kể cả khi gửi thẳng yêu cầu tới máy chủ | Test tự động đạt | `DebtCheckoutEndpointsTests` | ☐ |
| NT18 | Ví dụ kho ở mục 6.6 ra đúng tồn, giá vốn và lợi nhuận gộp | Test tự động đạt | `StockLedgerTests`, `ReportEndpointsTests` | ☐ |
| NT19 | Bấm Thu nợ, Lưu phiếu kho hoặc Lưu phiếu thu/chi/chuyển quỹ nhiều lần, hoặc gửi lại do mạng chậm, chỉ ghi một lần | Test tự động đạt | `DebtCollectionEndpointsTests`, `StockDocumentEndpointsTests` | ☐ |
| NT20 | Thu ngân không nhận được giá vốn và lợi nhuận trong bất kỳ dữ liệu nào máy chủ gửi về | Test tự động đạt | `SalesCatalogEndpointsTests`, `ReportEndpointsTests` | ☐ |
| NT21 | Tắt máy chủ, đóng và mở lại app, bán 3 đơn, bật máy chủ: đúng 3 hoá đơn, đúng giờ bán, doanh thu và quỹ khớp | Test tự động đạt | `OfflineSyncEndpointsTests` | ☐ |
| NT22 | Hai máy ngoại tuyến cùng thu một đơn lưu tạm: máy đồng bộ trước thành hoá đơn, đơn kia vào Đơn chờ xử lý, chưa tính doanh thu và quỹ | Test tự động đạt | `OfflineSyncEndpointsTests` | ☐ |
| NT23 | Điện thoại đặt sai giờ 3 tiếng trước lần kết nối gần nhất: giờ bán sau đồng bộ lệch không quá 1 phút | Test tự động đạt | `syncClock.test` | ☐ |
| NT24 | Gửi đơn có ghi nợ rồi ngắt kết nối quá 15 giây: app báo Chờ xác nhận, không báo thành công | Test tự động một phần; cần thử tay | `offlineSync.test` | ☐ |
| NT25 | Khoá thu ngân còn 2 đơn chờ trên điện thoại: chủ tiệm gửi hộ được, cả 2 vào Chờ xử lý và chưa tính doanh thu | Test tự động đạt | `OfflineSyncEndpointsTests` | ☐ |
| NT26 | Bán 2 lít khi chưa theo dõi kho, bật theo dõi, nhập tồn ban đầu 10 lít, rồi huỷ hoá đơn cũ: tồn vẫn 10 lít | Test tự động đạt | `OrderStockEndpointsTests` | ☐ |
| NT27 | Cấp cao nhất tải được bản sao lưu đã mã hoá trong lúc máy khác vẫn thu tiền được | Test tự động đạt | `BackupEndpointsTests` | ☐ |
| NT28 | Nạp file vào máy chủ trống, và nạp file mới hơn vào hệ thống bị lùi về dữ liệu cũ: cả hai lần số hoá đơn, doanh thu, số dư từng quỹ, công nợ, tồn, giá vốn, phòng trọ và ảnh CCCD khớp lúc tải | Test tự động đạt | `BackupImportTests` | ☐ |
| NT29 | File cũ hơn, rẽ nhánh, tiệm khác, khác phiên bản, sai mật khẩu, hỏng hoặc thiếu đuôi: không nạp, nói đúng lý do, dữ liệu không đổi | Test tự động đạt | `BackupImportTests` | ☐ |
| NT30 | Ngắt máy chủ giữa lúc nạp: mở lại thì dữ liệu như trước khi nạp | Thử tay đạt | – | ☐ |
| NT31 | File rửa xe không có dữ liệu nhà trọ và ngược lại | Test tự động đạt | `BackupImportTests` | ☐ |

### Phòng trọ

| Mã | Tiêu chí | Kết quả kiểm thử | Test chính | Người nhận |
|---|---|---|---|:---:|
| PNT01 | Ví dụ 1 ra đúng mọi con số | Test tự động đạt | `BillingRulesTests` | ☐ |
| PNT02 | Ví dụ 2 vào giữa tháng ra đúng tiền phòng lẻ ngày | Test tự động đạt | `BillingRulesTests` | ☐ |
| PNT03 | Số mới nhỏ hơn số cũ thì báo lỗi | Test tự động đạt | `BillingRulesTests` | ☐ |
| PNT04 | Ví dụ 4 thu một phần ra đúng còn nợ, doanh thu theo tháng, tiền thu theo ngày | Test tự động đạt | `RentalBillingEndpointsTests` | ☐ |
| PNT05 | Ví dụ 3 trả phòng ra đúng hoá đơn cuối và tiền trả lại khách | Test tự động đạt | `RentalMoveOutEndpointsTests` | ☐ |
| PNT06 | Ba cách tính nước ra đúng ví dụ 5 | Test tự động đạt | `BillingRulesTests` | ☐ |
| PNT07 | Báo cáo khu A không có số của khu B; tổng các khu bằng cộng từng khu | Test tự động đạt | `RentalReportEndpointsTests` | ☐ |
| PNT08 | Quản lý khu B không xem được khách, ảnh CCCD của khu A kể cả gõ thẳng đường dẫn | Test tự động đạt | `RentalLeasingEndpointsTests` | ☐ |
| PNT09 | Chủ tiệm rửa xe chưa được giao khu, thu ngân không vào được phòng trọ | Test tự động đạt | `RentalAccessEndpointsTests` | ☐ |
| PNT10 | Gửi lại cùng lần thu tiền (mạng chập chờn) không ghi hai lần | Test tự động đạt | `RentalBillingEndpointsTests` | ☐ |

## 3. Cần thử thực tế trước khi ký

Test tự động không thay được các việc này. Hiện **chưa có kết quả**.

| # | Việc | Đạt | Ghi chú |
|---|---|:---:|---|
| 1 | Bán, thu tiền, thu nợ, sổ quỹ, kho trên điện thoại Android và iPhone thật, cả khi đặt chữ lớn 130% | ☐ | |
| 2 | Tắt mạng, đóng mở lại app, bán 3 đơn, bật mạng: đủ 3 hoá đơn, không trùng (NT21) | ☐ | |
| 3 | Hai điện thoại mất mạng cùng thu một đơn lưu tạm: một đơn vào Chờ xử lý (NT22) | ☐ | |
| 4 | Gửi đơn có ghi nợ rồi ngắt mạng: app không báo thành công khi chưa chắc (NT24) | ☐ | |
| 5 | Xuất Excel, in A4 | ☐ | |
| 6 | Chụp ảnh CCCD, chốt chỉ số, chia sẻ hoá đơn qua Zalo | ☐ | |
| 7 | Cài xong theo hướng dẫn, làm hết phần Kiểm tra | ☐ | |
| 8 | Sao lưu lên Cloudflare R2 và nhận được email cảnh báo khi lỗi | ☐ | |
| 9 | Khôi phục thử lên một máy khác, số liệu khớp | ☐ | |
| 10 | Dùng song song với cách cũ 7 ngày: doanh thu và quỹ khớp | ☐ | |

## 4. Nhận bàn giao

- [ ] Mã nguồn và tài liệu ở thẻ `v1.0.0`.
- [ ] Tài khoản và khoá theo [danh sách nhận bàn giao](../guides/operations.md#6-nhận-bàn-giao).
- [ ] Đã đọc [giới hạn đã biết](../../CHANGELOG.md#giới-hạn-đã-biết).

## 5. Kết luận

☐ Đạt ☐ Đạt, có việc phải sửa ☐ Chưa đạt

Việc phải sửa và thời hạn: ........................................................................

| | Bên giao | Bên nhận |
|---|---|---|
| Họ tên | | |
| Ngày | | |
| Chữ ký | | |
