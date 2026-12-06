# Kế hoạch: giai đoạn 2, bán hàng

Ngày: 06/12/2026. Trạng thái: **xong phần code, đã rà** ([rà soát](2026-12-06-ra-soat-giai-doan-2.md)); còn thử trên điện thoại thật.

Yêu cầu (mục 13.1): F09–F24, F26, F38, F40. Xong khi: NT01, NT02, NT03, NT04, NT08, NT11, NT13, NT14; TC F03, F06, F07, F09, F17; và mọi TC của F trong giai đoạn (T8).

## 1. Quyết định của người dùng (06/12/2026)

| # | Câu hỏi | Chốt |
|---|---|---|
| R1 | Lệch thiết kế repository (rà soát giai đoạn 1) | Phần chung (đăng nhập, người dùng): sửa thiết kế cho khớp code, vì chỉ khoá một bảng, không có chuyện thứ tự khoá. Phần rửa xe: tách lại như thiết kế (`ICarWashRowLocks`, `I...Queries`) ngay đầu giai đoạn 2, trước khi làm thanh toán |
| T13 | Thu ngân gửi lại thanh toán sang hôm sau | Trả đủ hoá đơn cho đúng người đã thu (ngoại lệ của 2.2). Ghi vào tài liệu 1.20 |
| T7 | Giá trong đơn lưu tạm khác giá hiện tại lúc thanh toán | Không ghi nhật ký |
| G0 | Giai đoạn 0 chưa xong (chủ tiệm chưa duyệt M03–M06) | Làm theo wireframe mục 7, chủ tiệm góp ý sau trên app thật |

## 2. Phạm vi

| Có | Không có (để sau) |
|---|---|
| Hình thức thanh toán (M20) và tài khoản nhận tiền (form ở M13, chưa có số dư) | Số dư, sổ quỹ, phiếu tay (giai đoạn 3) |
| Khách hàng: tìm, thêm, sửa, cho phép nợ, ngừng dùng (F40, phần không nợ của M21) | Ghi nợ ở M06, thu nợ, số nợ (F41–F43, giai đoạn 3). M06 ẩn Ghi nợ |
| Tạo đơn M03, giỏ M04, sửa dòng M05; đơn đang nhập lưu trên máy (F38) | Bán khi mất mạng, hàng chờ, M25 (giai đoạn 4) |
| Lưu tạm, mở lại, huỷ đơn lưu tạm | Trừ kho, giá vốn tự tính (giai đoạn 3); dòng đơn vẫn chép giá vốn tay của sản phẩm lúc hoàn tất |
| Thanh toán M06, M07; phiếu thu tự tạo (F26) | M02 Tổng quan có số liệu (F35, giai đoạn 4) |
| Danh sách M08, chi tiết M09, bộ chọn thời gian đơn giản M18 (F34: Hôm nay, Tuỳ chỉnh) | Mục nhanh khác của M18 nếu thiếu thời gian (P2) |
| Huỷ hoá đơn có phiếu chi hoàn tiền; Huỷ và tạo lại | |
| Service worker lưu vỏ app (F38) | |

## 3. Các bước

Mỗi bước app vẫn chạy được, commit riêng.

| Bước | Làm | Kiểm tra |
|---|---|---|
| 0 | Tài liệu 1.20 (T13); thiết kế source base theo R1. `ICarWashRowLocks`, `ICatalogQueries`; bỏ khoá và kiểu đọc khỏi repository của CarWash | Build, test cũ qua; test kiến trúc |
| 1 | Hình thức thanh toán và tài khoản: API chủ tiệm; API danh sách tên cho M06 (cả hai vai trò, không số dư) | TC F16, F17; thu ngân bị chặn API quản lý |
| 2 | Khách hàng: API tìm, thêm, sửa; cho phép nợ, ngừng dùng chỉ chủ tiệm | TC F40 |
| 3 | Tính tiền đơn: `InvoiceCalculator` (C#) và `calculations/order.ts` (React), quy tắc 1–7, 13–15; ví dụ 6.2 dùng chung | NT02, NT04 phần số, ví dụ lệch |
| 4 | Danh mục bán hàng cho M03 (`/api/car-wash/sales/catalog`, không giá vốn) | NT20 phần danh mục |
| 5 | Lưu tạm, mở lại, huỷ đơn lưu tạm (N32, phiên bản) | Lưu tạm lần hai không mất; hai máy sửa cùng lúc; PostgreSQL thật |
| 6 | Thanh toán: `CheckoutPolicy`, `InvoiceWriter`, phiếu thu `FundEntry.ForSale` | NT04, NT14, F20, F15, F19; hai lần thanh toán song song |
| 7 | Danh sách, chi tiết đơn (`ISalesQueries`), quyền theo ngày, T13 | NT08, F21–F23; thu ngân không xem ngày khác |
| 8 | Huỷ hoá đơn, Huỷ và tạo lại, phiếu chi hoàn tiền | NT09, NT13; hai máy cùng huỷ |
| 9 | React: đơn đang nhập (reducer, lưu IndexedDB), M03, M04, M05; F09 | NT01, NT02, NT03, NT11, F38 |
| 10 | React: M06, M07 (giữ mã lần thanh toán) | NT04, F19, F20 |
| 11 | React: M08, M09, M18, huỷ | NT08, NT13 |
| 12 | React: M20 Hình thức thanh toán, tài khoản; M21 khách | F17, F40 |
| 13 | Service worker vỏ app | F38 |
| 14 | Rà giai đoạn bằng agent | |

## 4. Quy tắc áp dụng

- Khoá theo mục 5 thiết kế source base: mã chống trùng → đơn (`FOR UPDATE`) → khách → sản phẩm theo id (`FOR NO KEY UPDATE`) → bộ đếm.
- Thêm dòng đơn đọc sản phẩm có khoá, để không chạy đua với xoá sản phẩm.
- Giá dòng lấy lúc thêm vào đơn (B9, quy tắc 11). Dòng đã lưu trên máy chủ giữ đơn giá đã lưu. Dòng mới của sản phẩm thường: máy chủ lấy giá hiện tại; app gửi kèm đơn giá nó thấy, khác thì từ chối (`PRICE_CHANGED`) để app tải lại danh mục, không thu theo giá người bán không thấy. Sản phẩm nhập giá khi bán: đơn giá do app gửi.
- Thanh toán: app gửi số phải trả nó thấy; máy chủ tính lại, khác thì từ chối (`AMOUNT_MISMATCH`), không ghi.
- Thu ngân nhận kiểu trả về không có giá vốn; API đơn không có giá vốn cho cả hai vai trò (mục 6 thiết kế source base).
