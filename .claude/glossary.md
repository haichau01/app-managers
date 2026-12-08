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
| Giá vốn của dòng, lợi nhuận gộp | `CostAmount`, `GrossProfit` | 6.6 quy tắc 2, 3; chỉ chủ tiệm |
| Chênh lệch (niêm yết − doanh thu thuần) | `Difference` | 6.1 quy tắc 7, M17 |
| Chưa có giá vốn | `HasMissingCost` | 6.6 quy tắc 3 |
| Bán trực tiếp ở danh mục cha | `IsDirect` | Dòng "Trực tiếp" ở M15 |
| Xuất báo cáo, file xuất | `Export`, `ExportDocument` | M19; một mô hình cho cả Excel và bản in. Phần (sheet) là `ExportSection` |
| Khách còn nợ ở báo cáo công nợ | `Debtor` | Mục 10.6 |
| Bán khi mất mạng, đơn ngoại tuyến | `Offline`, `OfflineSale` | Mục 4.10 |
| Đơn chờ xử lý, ghi thành hoá đơn, bỏ | `PendingOrder`, `Record`, `Discard` | M25 |
| Số thực giữ, lý do vướng | `AmountKept`, `BlockReason` | 9.3 `don_cho_xu_ly` |
| Gửi hộ (chủ tiệm gửi đơn của người khác) | `SentOnBehalf` | Mục 4.10 |
| Tồn kho | `StockQuantity` | |
| Mảng kinh doanh | `BusinessLine` | |
| Hoá đơn | `Invoice` | Đơn đã hoàn tất, không có entity riêng |
| Nguồn của nhật ký (`nhat_ky.nguon`) | `ActorType` | Cột `actor_type`; `UserId` trống khi không phải `USER` |
| Cách trừ khi thu nợ (`phieu_thu_no.cach_tru`) | `AllocationMode` | Cột `allocation_mode` |

## Lớp dùng chung (mục 4 thiết kế source base)

| Khái niệm | Trong code | Ghi chú |
|---|---|---|
| Nơi duy nhất làm tròn tiền | `MoneyRounding` | `AppManagers.Shared/Common`; nửa đồng làm tròn lên (6.1, 16.2) |
| Giá sau giảm của hàng hoá | `ProductPricing.DiscountedPrice` | `CarWash.Domain/Catalog`; React: `discountedPrice` ở `calculations/` |
| Tính tiền đơn (quy tắc 1–7) | `OrderPricing` | `CarWash.Domain/Sales`; React: `priceOrder` ở `calculations/orderPricing.ts` |
| Thanh toán kết hợp, tiền thối (quy tắc 13–15) | `PaymentSettlement` | `CarWash.Domain/Sales`; React: `settlePayment` ở `calculations/paymentSettlement.ts` |
| Kiểm tra bước 2–5 khi thanh toán (4.3) | `CheckoutPolicy` | `CarWash.Domain/Sales`; trả `Proceed`, `Replay`, `Reject` |
| Nơi duy nhất ghi tồn kho | `Inventory.StockLedger` | |
| Tạo giao dịch quỹ theo loại | `FundEntry.ForSale`, `ForDebtCollection`, `ForRefund`, `ForStockPurchase`, `ForManual`, `ForTransfer` | Nhận mã phiếu đã cấp |
| So nội dung khi gửi lại phiếu | `IdempotencyCheck` | `CarWash.Domain/Common`; kết quả `New`, `Replay`, `Conflict` |
| Trạng thái màn hình | `ScreenState` | React |
| Lỗi API phía React | `ApiError` | Có `code` từ ProblemDetails |

Tiền dùng `long`, số lượng và phần trăm dùng `decimal`; không có kiểu bọc `Money`.

## Việc trên bản ghi (tên hàm và đường dẫn API)

| Tài liệu | Hàm | Đường dẫn | Ghi chú |
|---|---|---|---|
| Khoá, mở khoá người dùng | `Lock`, `Unlock` | `/lock`, `/unlock` | Chủ tiệm khoá (M20), khác khoá tạm khi sai mật khẩu |
| Đặt lại mật khẩu | `ResetPassword` | `/reset-password` | |
| Đổi tên danh mục | `Rename` | `PUT /name` | |
| Chuyển danh mục cha | `Move` | `PUT /parent` | |
| Ẩn, hiện danh mục | `Hide`, `Show` | `/hide`, `/show` | Ẩn ở M03, không xoá (F39) |
| Lên trên, xuống dưới | `MoveUp`, `MoveDown` | `/move-up`, `/move-down` | Thứ tự trong nhóm cùng cha (T32) |
| Ngừng bán, bán lại | `Discontinue`, `Resume` | `/discontinue`, `/resume` | Đổi trạng thái hàng hoá `ON_SALE` ↔ `DISCONTINUED` |
| Bật, tắt theo dõi kho | `StartStockTracking`, `StopStockTracking` | `/start-stock-tracking`, `/stop-stock-tracking` | M11; chỉ tắt được khi tồn bằng 0 |
| Lưu tạm, huỷ đơn lưu tạm | `SaveDraft`, `CancelDraft` | `POST /orders/drafts`, `/cancel-draft` | Cả hai vai trò |
| Thanh toán | `Checkout` | `POST /orders/checkout` | Cả hai vai trò; trả hoá đơn |
| Danh sách đơn (M08) | `ListOrders` | `GET /orders?tab=INVOICES|DRAFTS|CANCELLED&filter=ALL|OWING` | Thu ngân chỉ hôm nay; `OWING` chỉ hoá đơn còn nợ |
| Huỷ hoá đơn, Huỷ và tạo lại | `CancelInvoice`, `CancelAndRecreate` | `/cancel-invoice`, `/cancel-and-recreate` | Chỉ chủ tiệm |
| Cho phép nợ, bỏ cho phép nợ | `AllowDebt`, `DisallowDebt` | `/allow-debt`, `/disallow-debt` | Chỉ chủ tiệm (bảng 2.2) |
| Đặt tài khoản mặc định | `SetDefault` | `/set-default` | Tối đa một tài khoản mặc định (9.3) |
| Ngừng dùng, dùng lại | `Deactivate`, `Activate` | `/deactivate`, `/activate` | Tài khoản, hình thức thanh toán, khách hàng |
| Thu nợ (M22) | `CollectDebt` | `POST /debt-receipts` | Cả hai vai trò; mã chống trùng `idempotencyKey` |
| Huỷ phiếu thu nợ (M22) | `CancelDebtReceipt` | `POST /debt-receipts/{id}/cancel` | Chỉ chủ tiệm |
| Lưu phiếu kho (M24) | `CreateStockDocument` | `POST /stock-documents` | Chỉ chủ tiệm; loại `PURCHASE`, `STOCKTAKE`, `OPENING`; mã chống trùng `idempotencyKey` |
| Huỷ phiếu nhập (M24) | `CancelStockDocument` | `POST /stock-documents/{id}/cancel` | Chỉ chủ tiệm; kiểm kho, tồn ban đầu không huỷ |
| Chi tiết phiếu kho (M24) | `GetStockDocument` | `GET /stock-documents/{id}` | Chỉ chủ tiệm; có phiếu chi đi kèm |
| Tồn kho (M23) | `ListStock` | `GET /stock?search&categoryId&filter=ALL|OUT_OF_STOCK&page` | Chỉ chủ tiệm; hàng theo dõi kho theo trang 50; tổng giá trị tồn không đổi theo bộ lọc |
| Lịch sử nhập xuất (F44) | `ListStockMovements` | `GET /stock/{productId}/movements?page` | Chỉ chủ tiệm; mới nhất trước |
| Danh sách khách (M21) | `ListCustomers` | `GET /customers?search&filter=ALL|OWING&page` | Cả hai vai trò; tổng nợ chỉ chủ tiệm |
| Cảnh báo trùng số điện thoại (M21) | `ListPhoneMatches` | `GET /customers/phone-matches?phone&exceptCustomerId` | Cả hai vai trò |
| Báo cáo theo danh mục (M15) | `GetCategoryReport` | `GET /reports/categories?from&to` | Chỉ chủ tiệm; có giá vốn, lợi nhuận |
| Báo cáo theo hàng hoá (M16) | `GetProductReport` | `GET /reports/products?from&to&categoryId&search` | Chỉ chủ tiệm; danh mục lúc bán, danh mục cha gồm con |
| Tổng quan (M02) | `GetOverview` | `GET /overview?from&to` | Cả hai vai trò; thu ngân chỉ hôm nay; cùng truy vấn với M08 |
| Hoá đơn chứa một hàng hoá (M17) | `ListProductInvoices` | `GET /reports/products/{productId}/invoices?from&to&categoryId&sort&direction&page` | Chỉ chủ tiệm; tổng của mọi trang |
| Xuất báo cáo quỹ (M19) | `ExportFunds` | `GET /exports/funds?from&to&parts=CASH,BANK_ACCOUNTS,TOTAL&format=XLSX|JSON` | Chỉ chủ tiệm; JSON cho bản in |
| Xuất doanh thu 3 cấp (M19) | `ExportCategories`, `ExportProducts`, `ExportProductInvoices` | `GET /exports/report-categories`, `/exports/report-products`, `/exports/report-products/{productId}/invoices`; cùng tham số với `/reports/...` và `profit`, `format` | Chỉ chủ tiệm; mọi dòng, không chia trang |
| Xuất công nợ, tồn kho (M19) | `ExportDebts`, `ExportStock` | `GET /exports/debts?format`, `/exports/stock?format` | Chỉ chủ tiệm; tại lúc xuất |
| Giờ máy chủ, mã thiết bị (mục 4.10) | `GetSyncInfo` | `GET /sales/sync-info` | Cả hai vai trò |
| Gửi đơn bán khi mất mạng | `OfflineCheckout` | `POST /orders/offline-checkout` | Cả hai vai trò; kết quả `INVOICE` hoặc `PENDING`; thu ngân chỉ gửi đơn của mình |
| Đơn chờ xử lý (M25) | `ListPendingOrders`, `CountPendingOrders`, `GetPendingOrder`, `RecordPendingOrder`, `DiscardPendingOrder` | `GET /pending-orders`, `/pending-orders/count`, `/pending-orders/{id}`; `POST /pending-orders/{id}/record`, `/pending-orders/{id}/discard` | Chỉ chủ tiệm |
| Giao dịch sổ quỹ (M12) | `ListFundEntries` | `GET /fund-entries?scope=CASH|BANK_ACCOUNTS|TOTAL` | Chỉ chủ tiệm |
| Phiếu thu, chi, chuyển quỹ tay; huỷ phiếu (M14) | `CreateAsync`, `Cancel` | `POST /fund-entries`, `/fund-entries/{id}/cancel` | Chỉ chủ tiệm; mã chống trùng `idempotencyKey` |

## Mã lỗi API chung

Trường `code` trong ProblemDetails (mục 6 thiết kế source base). Lỗi nghiệp vụ có mã riêng; các mã dưới dùng khi lỗi không có mã riêng.

| Khi nào | `code` |
|---|---|
| Dữ liệu gửi lên sai hình thức (có danh sách lỗi theo trường) | `VALIDATION_FAILED` |
| Yêu cầu sai khác (400) | `BAD_REQUEST` |
| Chưa đăng nhập hoặc phiên đã hết (401) | `UNAUTHENTICATED` |
| Đã đăng nhập nhưng không có quyền (403) | `FORBIDDEN` |
| Yêu cầu ghi tới API không đến từ trang của app: thiếu `Origin` hoặc `Origin` lạ (403) | `ORIGIN_NOT_ALLOWED` |
| Không có đường dẫn hoặc dữ liệu (404) | `NOT_FOUND` |
| Đúng đường dẫn, sai phương thức (405) | `METHOD_NOT_ALLOWED` |
| Một máy thử đăng nhập hoặc đổi mật khẩu quá nhiều lần, tạm chặn (429, T21) | `TOO_MANY_ATTEMPTS` |
| Lỗi máy chủ (500) | `INTERNAL_ERROR` |
| Mã HTTP lỗi khác chưa có mã riêng | `HTTP_ERROR` |

Mã chỉ có ở React (`ApiError.code`), khi lỗi không đến từ app:

| Khi nào | `code` |
|---|---|
| Không gửi được yêu cầu, không tới được Caddy hay máy chủ: mất mạng, máy tắt | `NETWORK_UNAVAILABLE` |
| Có trả lời nhưng không phải JSON đúng dạng, ví dụ trang lỗi 502 của Caddy khi app đang tắt | `INVALID_RESPONSE` |

Không dùng `Transaction` cho giao dịch quỹ. Tên mọi cột ở phần "Cột của từng bảng".

## Mã lỗi nghiệp vụ

`BusinessRuleException.Code`, ra trường `code` của ProblemDetails. Loại lỗi (`Kind`): `Invalid`, `Forbidden`, `NotFound`, `Conflict`.

| Khi nào | `code` | Loại |
|---|---|---|
| Lệnh `init` khi đã có người dùng hoặc thông tin tiệm | `ALREADY_INITIALIZED` | `Conflict` |
| Tên đăng nhập không phải 4–30 ký tự không dấu | `INVALID_USERNAME` | `Invalid` |
| Mật khẩu dưới 8 ký tự | `PASSWORD_TOO_SHORT` | `Invalid` |
| Mật khẩu quá 128 ký tự | `PASSWORD_TOO_LONG` | `Invalid` |
| Đăng nhập sai tên hoặc mật khẩu (không nói rõ cái nào, F01) | `INVALID_CREDENTIALS` | `Invalid` |
| Đăng nhập hoặc đổi mật khẩu khi đang khoá tạm vì sai 5 lần (M01, T22) | `LOGIN_TEMPORARILY_LOCKED` | `Forbidden` |
| Đăng nhập đúng mật khẩu nhưng chủ tiệm đã khoá tài khoản (T4) | `USER_LOCKED` | `Forbidden` |
| Mã cài đặt app gửi lên không phải UUID | `INVALID_INSTALLATION_ID` | `Invalid` |
| Đổi mật khẩu mà mật khẩu hiện tại sai | `CURRENT_PASSWORD_WRONG` | `Invalid` |
| Lệnh `reset-password` với tên đăng nhập không có | `USER_NOT_FOUND` | `NotFound` |
| Lệnh `reset-test-data` khi chưa chạy `init` | `SHOP_NOT_INITIALIZED` | `NotFound` |
| Lệnh `reset-test-data` khi còn người đăng nhập (mục 4.7 bước 5) | `OPEN_SESSIONS_EXIST` | `Conflict` |
| Tên (tiệm, người dùng, danh mục, hàng hoá, quỹ, hình thức thanh toán) trống hoặc quá dài | `INVALID_NAME` | `Invalid` |
| Địa chỉ tiệm quá dài | `INVALID_ADDRESS` | `Invalid` |
| Số điện thoại tiệm quá dài hoặc có ký tự khác số, dấu cách, `+ . -`; số điện thoại khách không phải 9–11 chữ số (M04, M21) | `INVALID_PHONE` | `Invalid` |
| Thêm người dùng với tên đăng nhập đã có (M20) | `USERNAME_TAKEN` | `Conflict` |
| Khoá hoặc hạ vai trò chủ tiệm đang hoạt động cuối cùng (M20, T28) | `LAST_OWNER` | `Conflict` |
| Chủ tiệm tự khoá, tự đổi vai trò, tự đặt lại mật khẩu của mình ở M20 (T29) | `CANNOT_CHANGE_SELF` | `Forbidden` |
| Lọc nhật ký, danh sách đơn với ngày bắt đầu sau ngày kết thúc, hoặc chọn ngày tương lai (M18) | `INVALID_DATE_RANGE` | `Invalid` |
| Danh mục không có (M10) | `CATEGORY_NOT_FOUND` | `NotFound` |
| Tên danh mục trùng danh mục khác cùng cha, không phân biệt hoa thường (M10) | `CATEGORY_NAME_TAKEN` | `Conflict` |
| Danh mục cha là danh mục con, danh mục đang có con thành con, hoặc tự làm cha mình (F39) | `INVALID_PARENT_CATEGORY` | `Invalid` |
| Xoá danh mục còn danh mục con (M10) | `CATEGORY_HAS_CHILDREN` | `Conflict` |
| Xoá danh mục còn hàng hoá, kể cả ngừng bán (M10) | `CATEGORY_HAS_PRODUCTS` | `Conflict` |
| Xoá danh mục đã từng có hàng bán (F04) | `CATEGORY_HAS_SALES` | `Conflict` |
| Hàng hoá không có (M11) | `PRODUCT_NOT_FOUND` | `NotFound` |
| Giá bán ngoài 0–999.999.999, giá vốn âm hoặc quá 4 số lẻ (mục 5.2, 9.3) | `INVALID_PRICE` | `Invalid` |
| Giảm VNĐ âm hoặc lớn hơn giá bán; giảm % ngoài 0–100 hoặc quá 2 số lẻ (mục 5.2) | `INVALID_DISCOUNT` | `Invalid` |
| Đơn vị quá 20 ký tự (mục 5.2) | `INVALID_UNIT` | `Invalid` |
| Xoá hàng hoá đã có trong đơn, chỉ ngừng bán được (F06) | `PRODUCT_HAS_SALES` | `Conflict` |
| Tắt theo dõi kho khi tồn khác 0 (M11) | `STOCK_NOT_EMPTY` | `Conflict` |
| Quỹ, tài khoản không có (M13) | `FUND_NOT_FOUND` | `NotFound` |
| Tên quỹ, tài khoản trùng, không phân biệt hoa thường (M13) | `FUND_NAME_TAKEN` | `Conflict` |
| Tên ngân hàng quá 100 ký tự, số tài khoản quá 30 ký tự (M13) | `INVALID_BANK_DETAILS` | `Invalid` |
| Ngừng dùng tài khoản mặc định (M13) | `DEFAULT_FUND_CANNOT_BE_DEACTIVATED` | `Conflict` |
| Ngừng dùng tài khoản đang là tài khoản nhận tiền của một hình thức đang dùng | `FUND_USED_BY_PAYMENT_METHOD` | `Conflict` |
| Hình thức thanh toán không có (M20) | `PAYMENT_METHOD_NOT_FOUND` | `NotFound` |
| Tên hình thức thanh toán trùng, không phân biệt hoa thường (M20) | `PAYMENT_METHOD_NAME_TAKEN` | `Conflict` |
| Đổi loại hình thức đã dùng để thu tiền (M20) | `PAYMENT_METHOD_KIND_LOCKED` | `Conflict` |
| Ngừng dùng hình thức thanh toán cuối cùng (M20) | `LAST_PAYMENT_METHOD` | `Conflict` |
| Tài khoản nhận tiền không phải tài khoản đang dùng (M20, M13) | `INVALID_DEFAULT_FUND` | `Invalid` |
| Ngày bắt đầu của quỹ ở tương lai hoặc sau giao dịch đầu tiên của quỹ (M13) | `INVALID_FUND_START_DATE` | `Invalid` |
| Số dư ban đầu ngoài khoảng ±999.999.999.999đ (M13) | `INVALID_OPENING_BALANCE` | `Invalid` |
| Số tiền phiếu quỹ không lớn hơn 0 hoặc quá 999.999.999.999đ (M14) | `INVALID_FUND_ENTRY_AMOUNT` | `Invalid` |
| Thời gian phiếu quỹ ở tương lai hoặc trước ngày bắt đầu của quỹ (M14) | `INVALID_FUND_ENTRY_TIME` | `Invalid` |
| Chuyển quỹ vào chính quỹ đó (M14) | `SAME_FUND_TRANSFER` | `Invalid` |
| Tạo phiếu thu, chi, chuyển quỹ vào quỹ đã ngừng dùng (M14, T43) | `FUND_INACTIVE` | `Conflict` |
| Phiếu quỹ không có | `FUND_ENTRY_NOT_FOUND` | `NotFound` |
| Huỷ tay phiếu tự tạo từ hoá đơn, thu nợ, phiếu nhập (M14) | `FUND_ENTRY_NOT_MANUAL` | `Conflict` |
| Huỷ phiếu quỹ đã huỷ (N33) | `FUND_ENTRY_ALREADY_CANCELLED` | `Conflict` |
| Mã chống trùng của thu nợ, phiếu kho, phiếu quỹ không phải UUID | `INVALID_IDEMPOTENCY_KEY` | `Invalid` |
| Gửi lại cùng mã chống trùng nhưng khác nội dung (N31); kèm `documentId`, `documentCode` | `IDEMPOTENCY_KEY_REUSED` | `Conflict` |
| Khách hàng không có (M21) | `CUSTOMER_NOT_FOUND` | `NotFound` |
| Cho phép nợ khách không có số điện thoại và biển số, xoá trống cả hai khi đang được phép nợ hoặc còn nợ (M21), hoặc ghi nợ cho khách như vậy (M06, mục 4.8) | `DEBTOR_NOT_IDENTIFIABLE` | `Invalid` |
| Biển số quá 15 ký tự (M04, M21) | `INVALID_LICENSE_PLATE` | `Invalid` |
| Số lượng không lớn hơn 0, quá 9.999,999 hoặc quá 3 số lẻ (mục 5.3) | `INVALID_QUANTITY` | `Invalid` |
| Số lượng lẻ cho hàng hoá tắt "Cho phép số lượng lẻ" (F07) | `FRACTIONAL_QUANTITY_NOT_ALLOWED` | `Invalid` |
| Giảm giá dòng làm giá mới âm hoặc cao hơn đơn giá; giảm % ngoài 0–100 hoặc quá 2 số lẻ (M05) | `INVALID_LINE_DISCOUNT` | `Invalid` |
| Đơn giá của hàng hoá nhập giá khi bán không lớn hơn 0 (M05) | `INVALID_UNIT_PRICE` | `Invalid` |
| Giảm giá cả đơn vượt tổng thành tiền (quy tắc 4) | `ORDER_DISCOUNT_TOO_LARGE` | `Invalid` |
| Giảm giá cả đơn âm, hoặc % ngoài 0–100, quá 2 số lẻ | `INVALID_ORDER_DISCOUNT` | `Invalid` |
| Khoản thanh toán trái quy tắc 13–15 (M06) | `INVALID_PAYMENT` | `Invalid` |
| Khách trả chưa đủ mà không bật Ghi nợ (quy tắc 14); kèm `shortfall` | `PAYMENT_SHORT` | `Invalid` |
| Thu ngân ghi nợ cho khách chưa bật "Cho phép nợ" (4.3 bước 6, NT17) | `DEBT_NOT_ALLOWED` | `Forbidden` |
| Ghi nợ cho khách đã ngừng dùng (M06) | `DEBTOR_INACTIVE` | `Conflict` |
| Số tiền thu nợ không lớn hơn 0 hoặc quá 999.999.999.999đ (M22) | `INVALID_DEBT_COLLECTION_AMOUNT` | `Invalid` |
| Thu nợ vượt số còn nợ của khách hoặc của hoá đơn chọn, hoặc không còn nợ (6.5 quy tắc 3, M22); kèm `remainingDebt` | `DEBT_EXCEEDED` | `Conflict` |
| Phiếu thu nợ không có | `DEBT_RECEIPT_NOT_FOUND` | `NotFound` |
| Huỷ phiếu thu nợ đã huỷ (N33) | `DEBT_RECEIPT_ALREADY_CANCELLED` | `Conflict` |
| Huỷ phiếu thu nợ đã trừ vào hoá đơn đã huỷ (6.5 quy tắc 4) | `DEBT_RECEIPT_ON_CANCELLED_INVOICE` | `Conflict` |
| Phiếu kho không có dòng (M24) | `EMPTY_STOCK_DOCUMENT` | `Invalid` |
| Kiểm kho, tồn ban đầu có hai dòng cùng hàng | `DUPLICATE_STOCK_LINE` | `Invalid` |
| Giá một đơn vị ngoài 0 đến 999.999.999 (M24) | `INVALID_STOCK_UNIT_PRICE` | `Invalid` |
| Phiếu kho cho hàng chưa theo dõi tồn kho | `STOCK_NOT_TRACKED` | `Conflict` |
| Tồn đổi trong lúc kiểm (M24); kèm `productId`, `stockQuantity` | `STOCK_CHANGED` | `Conflict` |
| Tồn ban đầu lần hai trong một lần bật theo dõi (6.6 quy tắc 8) | `OPENING_STOCK_NOT_ALLOWED` | `Conflict` |
| Không có phiếu kho | `STOCK_DOCUMENT_NOT_FOUND` | `NotFound` |
| Huỷ phiếu kiểm kho hoặc tồn ban đầu | `STOCK_DOCUMENT_NOT_PURCHASE` | `Conflict` |
| Huỷ phiếu nhập đã huỷ | `STOCK_DOCUMENT_ALREADY_CANCELLED` | `Conflict` |
| Ngừng dùng khách còn nợ (M21); kèm `remainingDebt` | `CUSTOMER_HAS_DEBT` | `Conflict` |
| Lưu tạm hoặc thanh toán đơn không có dòng nào (M04) | `ORDER_EMPTY` | `Invalid` |
| Ghi chú dòng quá 200 ký tự (M05) | `INVALID_NOTE` | `Invalid` |
| Lý do huỷ trống hoặc quá 200 ký tự, hoặc lý do huỷ hoá đơn dưới 3 ký tự (M09, M14, M22) | `INVALID_CANCEL_REASON` | `Invalid` |
| Đơn không có | `ORDER_NOT_FOUND` | `NotFound` |
| Lưu tạm, huỷ đơn lưu tạm khi đơn đã hoàn tất hoặc đã huỷ (N32); kèm `status` | `ORDER_NOT_DRAFT` | `Conflict` |
| Lưu tạm với phiên bản cũ, máy khác vừa sửa (4.3 bước 5, N32) | `ORDER_VERSION_CONFLICT` | `Conflict` |
| Dòng mới gửi đơn giá khác giá hiện tại của hàng hoá (6.1 quy tắc 11); kèm `productId` | `PRICE_CHANGED` | `Conflict` |
| Mã chống trùng của đơn không phải UUID | `INVALID_CLIENT_ORDER_ID` | `Invalid` |
| Thu ngân xem đơn ngoài phạm vi bảng 2.2 | `ORDER_NOT_VISIBLE` | `Forbidden` |
| Thanh toán đơn đã có hoá đơn bằng mã lần thanh toán khác (4.3 bước 3); kèm `orderId`, `completedAt` | `ALREADY_PAID` | `Conflict` |
| Thanh toán đơn đã huỷ (4.3 bước 4) | `ORDER_CANCELLED` | `Conflict` |
| Không có đơn chờ xử lý | `PENDING_ORDER_NOT_FOUND` | `NotFound` |
| Đơn chờ đã được ghi hoặc bỏ | `PENDING_ORDER_ALREADY_RESOLVED` | `Conflict` |
| Lý do bỏ đơn chờ không phải 3–200 ký tự (M25) | `INVALID_DISCARD_REASON` | `Invalid` |
| Đơn ngoại tuyến có ghi nợ (mục 4.10) | `OFFLINE_DEBT_NOT_ALLOWED` | `Invalid` |
| Mã tạm không phải `T-<mã máy gửi>-...` | `INVALID_TEMPORARY_CODE` | `Invalid` |
| Ghi đơn chờ với giờ bán ở sau giờ máy chủ quá 1 phút (M25) | `SOLD_AT_IN_FUTURE` | `Invalid` |
| Thu ngân gửi đơn của người khác | `NOT_SELLER` | `Forbidden` |
| Số phải trả app gửi khác số máy chủ tính lại; kèm `amountDue` | `AMOUNT_MISMATCH` | `Conflict` |
| Mã lần thanh toán không phải UUID | `INVALID_PAYMENT_ATTEMPT_ID` | `Invalid` |
| Mã lần thanh toán đã dùng cho đơn khác (lỗi phía app) | `PAYMENT_ATTEMPT_REUSED` | `Conflict` |
| Hình thức hoặc quỹ nhận tiền không có, ngừng dùng hoặc sai loại (M06) | `PAYMENT_METHOD_UNAVAILABLE` | `Conflict` |
| Chuyển khoản mà không chọn tài khoản, hình thức không có tài khoản, tiệm chưa có tài khoản mặc định (M06) | `NO_RECEIVING_ACCOUNT` | `Invalid` |
| Huỷ hoá đơn đã huỷ (N33) | `ORDER_ALREADY_CANCELLED` | `Conflict` |
| Huỷ hoá đơn, Huỷ và tạo lại với đơn chưa thu tiền | `ORDER_NOT_COMPLETED` | `Conflict` |

## Việc ghi nhật ký

Giá trị cột `audit_logs.action`, chữ hoa tiếng Anh.

| Việc | `action` |
|---|---|
| Tạo người dùng (kể cả chủ tiệm đầu tiên ở lệnh `init`) | `CREATE_USER` |
| Tạo thông tin tiệm ở lệnh `init` | `CREATE_SHOP_SETTINGS` |
| Người dùng đổi mật khẩu của mình | `CHANGE_PASSWORD` |
| Đăng nhập được (mục 11.5); người làm là chính người đó, kèm máy | `LOGIN` |
| Khoá tạm sau 5 lần sai mật khẩu, ở M01 hoặc đổi mật khẩu (mục 11.5); người làm là hệ thống | `TEMPORARILY_LOCK_USER` |
| Đặt lại mật khẩu (lệnh `reset-password`, chủ tiệm ở M20) | `RESET_PASSWORD` |
| Sửa thông tin tiệm (M20) | `UPDATE_SHOP_SETTINGS` |
| Xoá dữ liệu thử (lệnh `reset-test-data`, mục 4.7 bước 5); ghi trên thông tin tiệm, kèm số dòng đã xoá | `RESET_TEST_DATA` |
| Sửa họ tên, vai trò người dùng (M20) | `UPDATE_USER` |
| Khoá người dùng (M20) | `LOCK_USER` |
| Mở khoá người dùng (M20) | `UNLOCK_USER` |
| Thêm danh mục (M10) | `CREATE_CATEGORY` |
| Đổi tên, chuyển danh mục cha, ẩn, hiện danh mục (M10) | `UPDATE_CATEGORY` |
| Đưa danh mục lên trên hoặc xuống dưới một bậc trong nhóm cùng cha (M10, T32) | `REORDER_CATEGORY` |
| Xoá danh mục (M10) | `DELETE_CATEGORY` |
| Thêm hàng hoá (M11) | `CREATE_PRODUCT` |
| Sửa hàng hoá, ngừng bán, bán lại (M11) | `UPDATE_PRODUCT` |
| Xoá hàng hoá (M11) | `DELETE_PRODUCT` |
| Thêm tài khoản nhận tiền (M13) | `CREATE_FUND` |
| Sửa, đặt mặc định, ngừng dùng, dùng lại tài khoản; sửa số dư ban đầu, ngày bắt đầu của quỹ (M13, F28) | `UPDATE_FUND` |
| Thêm hình thức thanh toán (M20) | `CREATE_PAYMENT_METHOD` |
| Sửa, ngừng dùng, dùng lại hình thức thanh toán (M20) | `UPDATE_PAYMENT_METHOD` |
| Tạo phiếu thu, chi, chuyển quỹ tay (M14, F27) | `CREATE_FUND_ENTRY` |
| Huỷ phiếu quỹ tay; chuyển quỹ huỷ cả hai đầu (M14, F27) | `CANCEL_FUND_ENTRY` |
| Thêm khách hàng (M21, M06) | `CREATE_CUSTOMER` |
| Sửa khách, cho phép nợ, bỏ cho phép nợ, ngừng dùng, dùng lại (M21) | `UPDATE_CUSTOMER` |
| Huỷ đơn lưu tạm (4.4) | `CANCEL_DRAFT_ORDER` |
| Huỷ hoá đơn (4.4, F36) | `CANCEL_INVOICE` |
| Huỷ và tạo lại: ghi trên hoá đơn cũ, kèm id đơn mới (4.4) | `RECREATE_INVOICE` |
| Ghi nợ khi thanh toán: ghi trên hoá đơn, kèm khách và số nợ (M06, mục 11.5) | `RECORD_DEBT` |
| Đơn bán lúc mất mạng có hàng khác giá hiện tại: ghi trên hoá đơn (mục 4.10) | `OFFLINE_PRICE_DIFFERS` |
| Ghi đơn chờ xử lý thành hoá đơn (M25) | `RECORD_PENDING_ORDER` |
| Bỏ đơn chờ xử lý (M25) | `DISCARD_PENDING_ORDER` |
| Thu nợ (M22, mục 11.5) | `CREATE_DEBT_RECEIPT` |
| Huỷ phiếu thu nợ (M22, mục 11.5) | `CANCEL_DEBT_RECEIPT` |
| Lưu phiếu kho (M24, mục 11.5) | `CREATE_STOCK_DOCUMENT` |
| Huỷ phiếu nhập (M24, mục 11.5) | `CANCEL_STOCK_DOCUMENT` |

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

## Cột của từng bảng

Cột trong cơ sở dữ liệu viết snake_case; thuộc tính C# là bản PascalCase của cùng tên (`payment_attempt_id` → `PaymentAttemptId`). Ý nghĩa, kiểu, ràng buộc theo mục 9.3.

**Cột chung:** `id` (`bigint identity`), `created_at` (`tao_luc`). Bảng sửa được có thêm `updated_at` (`sua_luc`). Bảng chỉ thêm không có `updated_at`: `audit_logs`, `stock_movements`, `payments`, `debt_allocations`, `stock_document_lines`.

**Cùng nghĩa thì cùng tên ở mọi bảng:**

| Tài liệu | Cột |
|---|---|
| ten | `name` |
| ma (mã người dùng thấy: SP, TN, NK, TB...) | `code` |
| loai | `kind` |
| trang_thai | `status` |
| thu_tu | `sort_order` |
| dang_dung | `is_active` |
| dien_thoai, so_dien_thoai | `phone` |
| bien_so | `license_plate` |
| ten_khong_dau | `unaccented_name` |
| so_tien | `amount` |
| khach_dua (tiền mặt), tien_thoi | `cash_received`, `change_amount` |
| thoi_gian (lúc tiền vào, ra) | `occurred_at` |
| ghi_chu | `note` |
| nguoi_tao_id | `created_by_id` |
| ly_do_huy, nguoi_huy_id, huy_luc | `cancel_reason`, `cancelled_by_id`, `cancelled_at` |
| ma_chong_trung (phiếu) | `idempotency_key` |
| mang_kinh_doanh | `business_line` |
| kieu_giam, giam_vnd, giam_phan_tram | `discount_type`, `discount_amount`, `discount_percent` |
| don_gia, thanh_tien | `unit_price`, `line_amount` |
| gia_von_don_vi | `unit_cost_price` |
| FK tới bảng khác | tên entity snake_case + `_id`: `order_id`, `fund_id`, `payment_method_id` (`hinh_thuc_id`) |

**Cột riêng của từng bảng** (không lặp các cột ở bảng trên):

| Bảng | Tài liệu → cột |
|---|---|
| `shop_settings` | ten_tiem → `name`; dia_chi → `address` |
| `counters` | loai → `prefix`; gia_tri → `last_value` |
| `devices` | ma_cai_dat → `installation_id` |
| `users` | ten_dang_nhap → `username`; ho_dem → `last_name`; ten_rieng → `first_name`; họ tên đầy đủ (chỉ tính, không lưu) → `full_name`; mat_khau_ma_hoa → `password_hash`; vai_tro → `role`; so_lan_sai → `failed_login_count`; khoa_tam_den → `locked_until` |
| `user_sessions` | ma_phien_ma_hoa → `token_hash`; dung_lan_cuoi → `last_used_at`; ket_thuc_luc → `ended_at` |
| `categories` | cha_id → `parent_id`; dang_an → `is_hidden` |
| `products` | gia_ban → `sale_price`; don_vi → `unit`; anh → `image_path`; cho_so_luong_le → `allows_fractional_quantity`; nhap_gia_khi_ban → `requires_price_at_sale`; theo_doi_ton → `is_stock_tracked`; theo_doi_tu → `stock_tracked_since`; ton_kho → `stock_quantity`; gia_von → `cost_price` |
| `orders` | ma_don → `order_code`; ma_hoa_don → `invoice_code`; ten_khach → `customer_name`; dien_thoai → `customer_phone`; ten_khach_khong_dau → `customer_unaccented_name`; tong_niem_yet → `total_list_amount`; tong_thanh_tien → `total_line_amount`; kieu_giam_don → `order_discount_type`; giam_don_phan_tram → `order_discount_percent`; giam_don → `order_discount_amount`; phai_tra → `amount_due`; khach_dua_tien_mat → `cash_received`; nguoi_thu_id → `collected_by_id`; hoan_tat_luc → `completed_at`; ghi_no → `debt_amount`; ma_chong_trung → `client_order_id`; ma_lan_thanh_toan → `payment_attempt_id`; ngoai_tuyen → `is_offline`; ket_noi_cuoi_luc → `last_connected_at`; ma_tam → `temporary_code`; dong_bo_luc → `synced_at`; tao_lai_tu_id → `recreated_from_order_id`; phien_ban → `version` |
| `order_lines` | thu_muc_id, ten_thu_muc → `category_id`, `category_name`; thu_muc_cha_id, ten_thu_muc_cha → `parent_category_id`, `parent_category_name`; ma_san_pham, ten_san_pham → `product_code`, `product_name`; don_vi → `unit`; so_luong → `quantity`; gia_moi → `discounted_price`; niem_yet → `list_amount`; giam_don_duoc_chia → `allocated_order_discount`; doanh_thu_thuan → `net_revenue`; gia_von → `cost_amount` |
| `payment_methods` | quy_mac_dinh_id → `default_fund_id` |
| `payments` | ten_hinh_thuc → `payment_method_name` |
| `funds` | ten_ngan_hang → `bank_name`; so_tai_khoan → `account_number`; so_du_ban_dau → `opening_balance`; ngay_bat_dau → `start_date`; la_mac_dinh → `is_default` |
| `fund_entries` | ma_phieu → `code`; chieu → `direction`; noi_dung → `description`; khoan_thanh_toan_id → `payment_id`; phieu_thu_no_id → `debt_receipt_id`; phan_bo_thu_no_id → `debt_allocation_id`; phieu_kho_id → `stock_document_id` |
| `customers` | cho_phep_no → `can_owe_debt` |
| `debt_receipts` | cach_tru → `allocation_mode` |
| `stock_documents` | nha_cung_cap → `supplier_name`; tong_tien → `total_amount` |
| `stock_document_lines` | so_luong → `quantity`; ton_so → `book_quantity` |
| `stock_movements` | so_luong → `quantity`; ton_sau → `stock_quantity_after`; gia_von_sau → `cost_price_after` |
| `pending_orders` | ma_lan_thanh_toan → `payment_attempt_id`; ma_chong_trung → `client_order_id`; ma_tam → `temporary_code`; nguoi_ban_id → `seller_id`; nguoi_gui_id → `sender_id`; tien_thuc_giu → `amount_kept`; tien_may_chu_tinh → `server_amount_due`; noi_dung → `payload`; ly_do_vuong → `block_reason`; nguoi_xu_ly_id → `resolved_by_id`; xu_ly_luc → `resolved_at` |
| `audit_logs` | nguon → `actor_type`; hanh_dong → `action`; doi_tuong, doi_tuong_id → `entity_type`, `entity_id`; truoc, sau → `old_values`, `new_values` |
