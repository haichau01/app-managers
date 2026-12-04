# Từ vựng trong code

Một khái niệm chỉ dùng một từ tiếng Anh. Ý nghĩa và ràng buộc xem mục 9.3 của tài liệu thiết kế; tên trong code và cơ sở dữ liệu theo file này. Thêm khái niệm mới thì thêm dòng ở đây trước khi viết code.

## Bảng và phân hệ sở hữu

Chỉ phân hệ sở hữu được ghi bảng của mình. `Records`, `Auth`, `Settings` thuộc `AppManagers.Shared`; các phân hệ còn lại thuộc module `CarWash`.

| Tài liệu 9.3 | Bảng | Entity | Phân hệ |
|---|---|---|---|
| `cai_dat_tiem` | `shop_settings` | `ShopSettings` | Settings |
| `bo_dem` | `counters` | `Counter` | Records |
| `nhat_ky` | `audit_logs` | `AuditLog` | Records |
| `nguoi_dung` | `users` | `User` | Auth |
| `phien_dang_nhap` | `user_sessions` | `UserSession` | Auth |
| `thiet_bi` | `devices` | `Device` | Auth |
| `thu_muc` | `categories` | `Category` | Catalog |
| `san_pham` | `products` | `Product` | Catalog |
| `quy` | `funds` | `Fund` | Cashbook |
| `hinh_thuc_thanh_toan` | `payment_methods` | `PaymentMethod` | Cashbook |
| `giao_dich_quy` | `fund_entries` | `FundEntry` | Cashbook |
| `khach_hang` | `customers` | `Customer` | Receivables |
| `phieu_thu_no` | `debt_receipts` | `DebtReceipt` | Receivables |
| `phan_bo_thu_no` | `debt_allocations` | `DebtAllocation` | Receivables |
| `phieu_kho` | `stock_documents` | `StockDocument` | Inventory |
| `dong_phieu_kho` | `stock_document_lines` | `StockDocumentLine` | Inventory |
| `bien_dong_kho` | `stock_movements` | `StockMovement` | Inventory |
| `don_hang` | `orders` | `Order` | Sales |
| `dong_don_hang` | `order_lines` | `OrderLine` | Sales |
| `khoan_thanh_toan` | `payments` | `Payment` | Sales |
| `don_cho_xu_ly` | `pending_orders` | `PendingOrder` | Sales |

Ngoại lệ: `products` có cột tồn và giá vốn. Với hàng đang theo dõi kho, hai cột này chỉ đổi qua `Inventory.StockLedger`.

## Trường dễ nhầm

| Tài liệu | Trong code | Ghi chú |
|---|---|---|
| Mã chống trùng của đơn | `ClientOrderId` | Giữ suốt đời đơn |
| Mã lần thanh toán | `PaymentAttemptId` | Khác mã trên (mục 4.3) |
| Mã chống trùng của phiếu | `IdempotencyKey` | Phiếu quỹ, thu nợ, kho |
| Đơn giá, giá mới | `UnitPrice`, `DiscountedPrice` | |
| Niêm yết, thành tiền, doanh thu thuần | `ListAmount`, `LineAmount`, `NetRevenue` | |
| Giảm đơn được chia | `AllocatedOrderDiscount` | |
| Khách phải trả | `AmountDue` | |
| Ghi nợ | `DebtAmount` | |
| Giá vốn | `CostPrice` | Không gửi cho thu ngân |
| Tồn kho | `StockQuantity` | |
| Mảng kinh doanh | `BusinessLine` | |
| Hoá đơn | `Invoice` | Đơn đã hoàn tất, không có entity riêng |
| Nguồn của nhật ký (`nhat_ky.nguon`) | `ActorType` | Cột `actor_type`; `UserId` trống khi không phải `USER` |
| Cách trừ khi thu nợ (`phieu_thu_no.cach_tru`) | `AllocationMode` | Cột `allocation_mode` |

## Lớp dùng chung (mục 4 thiết kế source base)

| Khái niệm | Trong code | Ghi chú |
|---|---|---|
| Nơi duy nhất ghi tồn kho | `Inventory.StockLedger` | |
| Tạo giao dịch quỹ theo loại | `FundEntry.ForSale`, `ForDebtCollection`, `ForRefund`, `ForStockPurchase`, `ForManual`, `ForTransfer` | Nhận mã phiếu đã cấp |
| So nội dung khi gửi lại phiếu | `IdempotencyCheck` | `CarWash.Domain/Common`; kết quả `New`, `Replay`, `Conflict` |
| Trạng thái màn hình | `ScreenState` | React |
| Lỗi API phía React | `ApiError` | Có `code` từ ProblemDetails |

Tiền dùng `long`, số lượng và phần trăm dùng `decimal`; không có kiểu bọc `Money`.

## Mã lỗi API chung

Trường `code` trong ProblemDetails (mục 6 thiết kế source base). Lỗi nghiệp vụ có mã riêng; các mã dưới dùng khi lỗi không có mã riêng.

| Khi nào | `code` |
|---|---|
| Dữ liệu gửi lên sai hình thức (có danh sách lỗi theo trường) | `VALIDATION_FAILED` |
| Yêu cầu sai khác (400) | `BAD_REQUEST` |
| Không có đường dẫn hoặc dữ liệu (404) | `NOT_FOUND` |
| Đúng đường dẫn, sai phương thức (405) | `METHOD_NOT_ALLOWED` |
| Lỗi máy chủ (500) | `INTERNAL_ERROR` |
| Mã HTTP lỗi khác chưa có mã riêng | `HTTP_ERROR` |

Không dùng `Transaction` cho giao dịch quỹ. Tên các cột còn lại bổ sung trước migration đầu tiên.

## Giá trị enum

Dùng chung cho cơ sở dữ liệu và JSON.

| Tài liệu | Trong code |
|---|---|
| CHU_TIEM, THU_NGAN | `OWNER`, `CASHIER` |
| HOAT_DONG, KHOA | `ACTIVE`, `LOCKED` |
| DANG_BAN, NGUNG_BAN | `ON_SALE`, `DISCONTINUED` |
| LUU_TAM, HOAN_TAT, DA_HUY (đơn) | `DRAFT`, `COMPLETED`, `CANCELLED` |
| VND, PHAN_TRAM, GIA_MOI | `AMOUNT`, `PERCENT`, `NEW_PRICE` |
| TIEN_MAT, CHUYEN_KHOAN (hình thức) | `CASH`, `BANK_TRANSFER` |
| TIEN_MAT, TAI_KHOAN (quỹ) | `CASH`, `BANK_ACCOUNT` |
| THU, CHI | `IN`, `OUT` |
| BAN_HANG, THU_NO, HOAN_TIEN, NHAP_HANG | `SALE`, `DEBT_COLLECTION`, `REFUND`, `STOCK_PURCHASE` |
| THU_KHAC, CHI_KHAC, CHUYEN_QUY | `OTHER_IN`, `OTHER_OUT`, `FUND_TRANSFER` |
| HIEU_LUC, DA_HUY (phiếu) | `ACTIVE`, `CANCELLED` |
| NHAP, KIEM_KHO, TON_DAU | `PURCHASE`, `STOCKTAKE`, `OPENING` |
| BAN, HUY_BAN, HUY_NHAP | `SALE`, `SALE_CANCELLED`, `PURCHASE_CANCELLED` |
| CHO, DA_GHI, DA_BO | `WAITING`, `RECORDED`, `DISCARDED` |
| RUA_XE | `CAR_WASH` |
| NGUOI_DUNG, ADMIN, HE_THONG (nguồn nhật ký) | `USER`, `ADMIN`, `SYSTEM` |
| CU_NHAT_TRUOC, MOT_HOA_DON (cách trừ khi thu nợ) | `OLDEST_FIRST`, `SINGLE_INVOICE` |

Giữ nguyên mã người dùng thấy: DH, HD, SP, PT, PC, CQ, TN, NK, KK, TD, TB.
