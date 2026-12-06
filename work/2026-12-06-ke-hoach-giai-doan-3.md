# Kế hoạch: giai đoạn 3, quỹ, nợ, kho

Ngày: 06/12/2026. Trạng thái: **xong bước 1–12** ([rà soát](2026-12-06-ra-soat-giai-doan-3.md)).

Yêu cầu (mục 13.1, bản 1.21): F25, F27, F28, F34; F41, F42, phần xem của F43; F44–F46. Xong khi: NT07 phần số trên màn hình, NT09, NT12, NT16, NT17, NT19, NT26; phần tồn và giá vốn của NT18; và mọi TC của F trong giai đoạn.

Bảng dữ liệu đã có từ giai đoạn 1 (`fund_entries`, `debt_receipts`, `debt_allocations`, `stock_documents`, `stock_movements`, cột kho của `products`). Entity Inventory, Receivables mới có khung. Giai đoạn này chủ yếu thêm use case, truy vấn, màn hình; migration chỉ khi thiếu cột hay ràng buộc.

## 1. Quyết định của người dùng (06/12/2026)

| # | Câu hỏi | Chốt |
|---|---|---|
| G1 | Xuất file báo cáo quỹ (F29, phần "file xuất khớp màn hình" của NT07) và công nợ (F43) cần thư viện Excel, PDF và màn M19. Làm ở giai đoạn 3 hay dời sang giai đoạn 4 cùng xuất báo cáo F30–F33? | Dời sang giai đoạn 4 (tài liệu 1.21, T41). Giai đoạn 3 vẫn có đủ số trên màn hình |
| Q1 (rà GĐ2) | M21 cảnh báo trùng số điện thoại | Làm ở bước 5 cùng phần nợ |
| Q2 (rà GĐ2) | Danh sách khách trả về toàn bộ | Chia trang, 50 khách mỗi lần, nút Xem thêm như M08. Làm ở bước 5 |
| Q3 (rà GĐ2) | Huỷ và tạo lại khi sản phẩm đã tắt số lượng lẻ | Bắt người bán sửa số lượng trước khi thanh toán. Sửa riêng trước bước 1 |
| Q4 (rà GĐ2) | Tài khoản chọn ở M06 ưu tiên hơn tài khoản của hình thức | Cho đổi, giữ như hiện tại |

## 2. Phạm vi

| Có | Không có (để sau) |
|---|---|
| M12 sổ quỹ 3 tab, M13 số dư từng quỹ, sửa số dư ban đầu (F25, F28) | Xuất file, M19 (giai đoạn 4, T41) |
| M14 phiếu thu, chi, chuyển quỹ; huỷ phiếu kèm lý do (F27, F28) | Kiểm quỹ cuối ca (bản sau) |
| M06 Ghi nợ; huỷ hoá đơn có nợ (F41, 6.5 quy tắc 5) | Ghi nợ khi mất mạng (bản sau) |
| M21 phần nợ, M22 thu nợ, huỷ phiếu thu nợ (F42) | Báo cáo lợi nhuận gộp (F47, giai đoạn 4) |
| Kho: công tắc ở M11, M23, M24 (nhập hàng, kiểm kho, tồn ban đầu), trừ kho khi bán, cộng lại khi huỷ (F44–F46) | Định mức vật tư, cảnh báo sắp hết (bản sau) |

## 3. Các bước

Mỗi bước app vẫn chạy được, commit riêng. Máy chủ trước, React sau, theo thứ tự quỹ → nợ → kho vì nợ và kho đều ghi phiếu quỹ.

| Bước | Làm | Kiểm tra |
|---|---|---|
| 1 | Số dư quỹ theo kỳ (`ICashbookQueries`): đầu kỳ, thu, chi, cuối kỳ cho từng quỹ, tiền mặt, ngân hàng, tổng; chia ngày theo giờ Việt Nam. Sửa số dư ban đầu, ngày bắt đầu (M13), có nhật ký | NT07 phần số; chuyển quỹ không đổi tổng; chủ tiệm mới xem được |
| 2 | Phiếu thu, chi, chuyển quỹ tay: mã chống trùng qua `IdempotencyCheck`, mã PT/PC/CQ từ `counters`, ghi lùi ngày không trước ngày bắt đầu quỹ; huỷ phiếu kèm lý do; phiếu tự tạo từ đơn không huỷ tay | NT12, NT19, F27; PostgreSQL thật, gửi song song |
| 3 | Danh sách giao dịch M12 (lọc loại, quỹ; lọc không đổi 4 số), chi tiết phiếu | F25 |
| 4 | Ghi nợ khi thanh toán: bước 6 mục 4.3 trong `CheckoutPolicy`, khoá khách; thu ngân chỉ ghi nợ khách "Cho phép nợ". Phần hoàn tiền thu nợ khi huỷ hoá đơn dời sang bước 5, vì cần phiếu thu nợ | NT16 (dòng 01/12, 04/12), NT17, NT09 |
| 5 | Huỷ hoá đơn hoàn cả tiền thu nợ theo từng quỹ (6.5 quy tắc 5). Thu nợ: cũ nhất trước hoặc một hoá đơn, không vượt số nợ, tiền thối; huỷ phiếu thu nợ (chủ tiệm), khoá theo mục 5 thiết kế source base. Nợ của khách, lọc Đang nợ, tổng nợ (chủ tiệm), cảnh báo trùng số điện thoại | NT16 đủ, NT19, 6.5 quy tắc 4 |
| 6 | Kho, phần tính: `StockLedger` (bình quân 4 số lẻ, tồn âm, tồn ban đầu theo N29, kiểm kho, huỷ phiếu nhập) | Ví dụ 6.6, NT26 bằng unit test |
| 7 | Kho, phần ghi: bật/tắt theo dõi (tắt khi tồn bằng 0), phiếu nhập có phiếu chi tuỳ chọn, kiểm kho, tồn ban đầu; thanh toán trừ kho và lấy giá vốn bình quân; huỷ hoá đơn cộng lại đúng biến động `BAN` của hoá đơn | NT18 phần tồn, giá vốn; NT26; NT19 phiếu kho |
| 8 | Truy vấn kho: M23 (giá trị tồn, lọc hết hoặc âm), lịch sử nhập xuất; số tồn ở M03 cho cả hai vai trò, không giá vốn | Thu ngân không nhận giá vốn |
| 9 | React: M12, M13 số dư, M14, chi tiết phiếu, huỷ phiếu | NT07, NT12, NT19 phía app |
| 10 | React: M06 Ghi nợ, M21 phần nợ, M22, M09 nút Thu nợ | NT16, NT17 |
| 11 | React: công tắc kho ở M11, M23, M24, số tồn ở M03 | NT18, NT26 |
| 12 | Rà giai đoạn bằng agent | |

## 4. Quy tắc áp dụng

- Khoá theo mục 5 thiết kế source base: mã chống trùng → đơn → phiếu (thu nợ, kho, quỹ) → khách → sản phẩm theo id → bộ đếm.
- Huỷ phiếu thu nợ: đọc đơn được phân bổ → khoá đơn → khoá phiếu → khoá khách. Không huỷ được nếu đã trừ vào hoá đơn đã huỷ (6.5 quy tắc 4).
- Huỷ phiếu nhập: khoá phiếu kho → phiếu chi đi kèm → sản phẩm.
- Doanh thu khác tổng thu quỹ: thu nợ, số dư ban đầu, chuyển quỹ không phải doanh thu.
- Thu ngân: thu nợ được, không thấy số dư quỹ, tổng nợ, giá vốn.

## 5. Lệch so với tài liệu khi làm

- Bước 11 (M11): công tắc Theo dõi tồn kho đặt ở trang sản phẩm, không nằm trong form thêm/sửa như bố cục M11. Lý do: bật, tắt gọi máy chủ ngay (bật xong mở M24 tồn ban đầu, tắt chỉ khi tồn bằng 0), không đi cùng nút Lưu của form. Form sửa vẫn có ô Giá vốn, chỉ xem khi đang theo dõi.
