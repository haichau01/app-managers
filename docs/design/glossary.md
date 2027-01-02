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
| `loai_chi` | `expense_types` | `ExpenseType` | Cashbook |
| `giao_dich_quy` | `fund_entries` | `FundEntry` | Cashbook |
| `khach_hang` | `customers` | `Customer` | Receivables |
| `phieu_thu_no` | `debt_receipts` | `DebtReceipt` | Receivables |
| `phan_bo_thu_no` | `debt_allocations` | `DebtAllocation` | Receivables |
| `phieu_kho` | `stock_documents` | `StockDocument` | Inventory |
| `dong_phieu_kho` | `stock_document_lines` | `StockDocumentLine` | Inventory |
| `bien_dong_kho` | `stock_movements` | `StockMovement` | Inventory |
| `thung_rac` | `trash_entries` | `CarWashTrashEntry` | Trash |
| `ban_ghi_da_xoa` | `purged_rows` | `CarWashPurgedRow` | Trash |
| `don_hang` | `orders` | `Order` | Sales |
| `dong_don_hang` | `order_lines` | `OrderLine` | Sales |
| `khoan_thanh_toan` | `payments` | `Payment` | Sales |
| `don_cho_xu_ly` | `pending_orders` | `PendingOrder` | Sales |

Ngoại lệ: `products` có cột tồn và giá vốn. Với hàng đang theo dõi kho, hai cột này chỉ đổi qua `Inventory.StockLedger`.

### Phòng trọ (schema `rental`)

Thuộc module `Rental` (mục 17.9). Tên bảng trùng tên bảng rửa xe được (`funds`, `audit_logs`) vì khác schema.

| Tài liệu 17.9 | Bảng | Entity | Phân hệ |
|---|---|---|---|
| `khu_tro` (giao diện ghi "Nhà trọ", không ghi "Khu") | `properties` | `Property` | Properties |
| `phong` | `rooms` | `Room` | Properties |
| `phi_dich_vu` | `service_fees` | `ServiceFee` | Properties |
| `quy_khu` | `funds` | `Fund` | Cashbook |
| `giao_dich_quy_khu` | `fund_entries` | `FundEntry` | Cashbook |
| `quan_ly_khu` | `property_managers` | `PropertyManager` | Access |
| `khach_thue` | `tenants` | `Tenant` | Leasing |
| `anh_cccd` | `tenant_documents` | `TenantDocument` | Leasing |
| `hop_dong` | `leases` | `Lease` | Leasing |
| `nguoi_o_cung` | `lease_occupants` | `LeaseOccupant` | Leasing |
| `phi_cua_hop_dong` | `lease_service_fees` | `LeaseServiceFee` | Leasing |
| `chi_so` | `meter_readings` | `MeterReading` | Leasing |
| `hoa_don_phong` | `bills` | `Bill` | Billing |
| `dong_hoa_don_phong` | `bill_lines` | `BillLine` | Billing |
| `phan_bo_thu` | `bill_allocations` | `BillAllocation` | Billing |
| `tru_coc` | `deposit_deductions` | `DepositDeduction` | Billing |
| `thung_rac_khu` | `trash_entries` | `RentalTrashEntry` | Trash |
| `ban_ghi_da_xoa_khu` | `purged_rows` | `RentalPurgedRow` | Trash |
| `nhat_ky` | `audit_logs` | `RentalAuditLog` | Records |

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

## Lớp dùng chung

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
| Một phần của bản sao lưu (rửa xe, nhà trọ) | `BackupModule` | Tên `car-wash`, `rental` như lệnh `reset-test-data`; module khai bảng ở `BackupModuleData` |
| Trạng thái màn hình | `ScreenState` | React |
| Lỗi API phía React | `ApiError` | Có `code` từ ProblemDetails |

Tiền dùng `long`, số lượng và phần trăm dùng `decimal`; không có kiểu bọc `Money`.

## Việc trên bản ghi (tên hàm và đường dẫn API)

| Tài liệu | Hàm | Đường dẫn | Ghi chú |
|---|---|---|---|
| Khoá, mở khoá người dùng | `Lock`, `Unlock` | `/lock`, `/unlock` | Chủ tiệm khoá (M20), khác khoá tạm khi sai mật khẩu |
| Đặt lại mật khẩu | `ResetPassword` | `/reset-password` | |
| Tải bản sao lưu; lần tải gần nhất (M26) | `DownloadBackup`, `ListLastDownloads` | `POST /api/backups/download`, `GET /api/backups/last-downloads` | Chỉ cấp cao nhất |
| Kiểm tra file sao lưu: so với hệ thống (M26) | `Compare` | `POST /api/backups/compare` | Kết quả `BackupOutcome`: `FILE_NEWER`, `UP_TO_DATE`, `DIVERGED`, `UNUSABLE` |
| Nạp bản sao lưu vào hệ thống đang chạy (M26) | `ImportNewer` | `POST /api/backups/import` | Cửa chặn ghi lúc nạp: `BackupImportGate` |
| Hỏi lại kết quả lần nạp khi mất kết nối | `FindStatus` | `GET /api/backups/imports/{importId}` | Không cần đăng nhập; `RUNNING`, `SUCCEEDED`, `NOT_IMPORTED` |
| Nạp bản sao lưu vào máy chủ trống (lệnh `import-backup`) | `ImportIntoEmpty` | Không có API | Nơi nạp: `BackupImporter`; đưa vào bảng tạm: `Stage` |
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
| Xoá, khôi phục tài khoản của tiệm và quản lý khu (F54) | `DeleteAsync`, `RestoreAsync` ở `UserTrashService` | `DELETE /api/users/{userId}`, `/restore`, `GET /api/users/trash` | Chỉ cấp cao nhất và Quản trị |
| Thùng rác rửa xe: xoá, khôi phục, xoá hẳn mọi loại mục (F54, M28) | `DeleteAsync`, `RestoreAsync`, `PurgeAsync`, `ListAsync` | `/trash`, `/trash/{entryId}/restore`, `DELETE /trash/{entryId}` | `kind` theo "Loại mục xoá được" |
| Bảng ảnh hưởng trước khi xoá, khôi phục (mục 4.12) | `PreviewDeletionAsync`, `PreviewRestoreAsync` | `GET /trash/deletion-impact`, `/trash/{entryId}/restore-impact` | Làm thử rồi huỷ; trả `fingerprint` để gửi lại khi xác nhận |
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

### Phòng trọ (đường dẫn sau `/api/rental`)

| Tài liệu | Hàm | Đường dẫn | Ghi chú |
|---|---|---|---|
| Tôi vào được khu nào | `GetView` | `GET /access` | Mọi người đã đăng nhập; trống khi không được giao khu |
| Xem, sửa cài đặt khu (PM04) | `GetAsync`, `UpdateAsync` | `GET`, `PUT /properties/{propertyId}` | Không sửa được mã ngắn |
| Phòng (PM02, PM05) | `ListAsync`, `GetAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync` | `/properties/{propertyId}/rooms`, `/rooms/{roomId}` | `DeleteAsync` chỉ xoá phòng chưa từng cho thuê |
| Thùng rác nhà trọ: chuyển vào, khôi phục, xoá hẳn (PF25) | `MoveToTrashAsync`, `RestoreAsync`, `DeletePermanentlyAsync`, cột `deleted_at`, `deleted_by_id` | `DELETE /admin/properties/{propertyId}`, `/admin/trash` | Cả khu; mục trong khu ở dòng "Thùng rác của khu" |
| Phí dịch vụ (PM04) | như trên | `/properties/{propertyId}/service-fees`, `/service-fees/{serviceFeeId}` | Ngừng dùng bằng `isActive` |
| Quỹ của khu: số dư, thêm tài khoản, số dư ban đầu (PM12, PM16) | `ListAsync`, `CreateBankAccountAsync`, `UpdateAsync` | `/properties/{propertyId}/funds`, `/funds/{fundId}` | Quỹ tiền mặt chỉ sửa được số dư ban đầu, ngày bắt đầu |
| Phiếu thu, chi, chuyển quỹ của khu; huỷ phiếu (PM12) | `ListAsync`, `GetAsync`, `CreateAsync`, `CancelAsync` | `/properties/{propertyId}/fund-entries`, `/fund-entries/{fundEntryId}`, `/cancel` | `toFundId` của khu khác: chỉ cấp cao nhất |
| Khách thuê; ảnh CCCD từng mặt `FRONT`, `BACK` (PM06) | `ListAsync`, `GetAsync`, `CreateAsync`, `UpdateAsync`, `GetDocumentAsync`, `SaveDocumentAsync` | `/properties/{propertyId}/tenants`, `/tenants/{tenantId}`, `/tenants/{tenantId}/documents/{side}` | Danh sách không có số CCCD; thân `PUT` ảnh là chính nội dung ảnh; thêm khách có mã chống trùng `idempotencyKey` |
| Tạo, sửa hợp đồng (PM07) | `CreateAsync`, `UpdateAsync` | `POST /properties/{propertyId}/rooms/{roomId}/leases`, `PUT /leases/{leaseId}` | Mã chống trùng `idempotencyKey`; tạo là nhận cọc luôn |
| Nhận nốt tiền cọc; bỏ tên người ở cùng | `ReceiveDepositAsync`, `RemoveOccupantAsync` | `POST /leases/{leaseId}/deposits`, `DELETE /leases/{leaseId}/occupants/{tenantId}` | Thêm người ở cùng: `POST /tenants` kèm `coOccupantOfLeaseId` |
| Thu tiền phòng (PM10) | `CollectAsync` | `POST /leases/{leaseId}/rent-receipts` | Mã chống trùng `idempotencyKey`; huỷ như mọi phiếu quỹ: `POST /fund-entries/{id}/cancel` |
| Xoá hợp đồng tạo nhầm (PM03) | `CancelAsync` | `POST /leases/{leaseId}/cancel` | Bắt buộc lý do; huỷ luôn phiếu nhận cọc |
| Trả phòng: xem trước quyết toán, trả phòng, huỷ trả phòng (PM11) | `PreviewAsync`, `MoveOutAsync`, `CancelAsync` | `POST /leases/{leaseId}/move-out/preview`, `/move-out`, `/move-out/cancel` | Mã chống trùng `idempotencyKey`; gửi lại số tiền trả khách đã thấy ở bản xem trước |
| Bảng chốt chỉ số của một kỳ (PM08) | `GetMeterSheetAsync` | `GET /properties/{propertyId}/meter-sheet?period=2026-12` | Kỳ (tháng) là `period`, trong code là `BillingPeriod` |
| Xem trước hoá đơn từ chỉ số đang gõ (PM08) | `PreviewAsync` | `POST /properties/{propertyId}/bills/preview` | Không ghi gì |
| Lưu chỉ số và tạo hoá đơn (PM08) | `CreateAsync` | `POST /properties/{propertyId}/bills` | Một hoá đơn chưa huỷ mỗi hợp đồng mỗi kỳ, nên gửi lại không ghi hai lần |
| Hoá đơn theo kỳ, chi tiết, khoản cộng trừ, huỷ (PM09, PM10) | `ListAsync`, `GetAsync`, `SetAdjustmentsAsync`, `CancelAsync` | `GET /properties/{propertyId}/bills?period=`, `/bills/{billId}`, `PUT /adjustments`, `POST /cancel` | |
| Thùng rác của khu (PF26), bảng ảnh hưởng | như rửa xe | `/properties/{propertyId}/trash` | Xoá cả khu: `GET /admin/properties/{propertyId}/deletion-impact` |
| Xoá ảnh CCCD của khách đã trả phòng | `DeleteDocumentsAsync` | `DELETE /admin/properties/{propertyId}/tenants/{tenantId}/documents` | Chỉ cấp cao nhất |
| Nhật ký của khu, mọi khu | `ListOfPropertyAsync`, `ListAsync` | `GET /properties/{propertyId}/audit-logs`, `GET /admin/audit-logs` | Mọi khu: chỉ cấp cao nhất |
| Thêm khu, danh sách khu (PM14) | `CreateAsync`, `ListAsync` | `/admin/properties` | Chỉ cấp cao nhất, cả các dòng dưới |
| Bật, tắt bảo trì | `StartMaintenance`, `EndMaintenance` | `/admin/properties/{propertyId}/start-maintenance`, `/end-maintenance` | |
| Tài khoản quản lý khu | `CreateAsync`, `UpdateAsync`, `LockAsync`, `UnlockAsync`, `ResetPasswordAsync` | `/admin/managers`, `/admin/managers/{userId}`, `/lock`, `/unlock`, `/reset-password` | |
| Giao khu, bỏ giao khu cho chủ tiệm | `AssignOwner`, `UnassignOwner` | `PUT`, `DELETE /admin/owners/{userId}/property`; `GET /admin/assignable-owners` | Không đăng xuất (D23) |
| Tổng quan khu (PM01), báo cáo tháng của khu (PM13) | `GetOverviewAsync`, `GetAsync` | `GET /properties/{propertyId}/overview`, `/report?period=2026-12` | Doanh thu theo khoản `RevenueBreakdown`; `receivedAmount` gồm phần trừ cọc; `debtAmount` là nợ của hoá đơn kỳ đó |
| Xuất Excel báo cáo tháng (PF23) | `RentalReportWorkbook` | `GET /properties/{propertyId}/report/excel?period=`, `/admin/report/excel?period=` | Mỗi khu một cột; nhiều khu thì có cột Tổng |
| Báo cáo mọi khu (PM13) | `GetAllAsync` | `GET /admin/report?period=2026-12` | Chỉ cấp cao nhất; cùng truy vấn với báo cáo khu |
| Phòng còn nợ, hợp đồng sắp hết hạn, phòng trống, phòng chưa chốt số | `IndebtedRoom`, `ExpiringLease`, `VacantRoom`, `unreadRoomCount` | | Việc cần làm ở PM01 |

## Mã lỗi API chung

Trường `code` trong ProblemDetails. Lỗi nghiệp vụ có mã riêng; các mã dưới dùng khi lỗi không có mã riêng.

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
| Tải bản sao lưu: không chọn phần nào hoặc tên phần lạ (M26) | `INVALID_BACKUP_MODULES` | `Invalid` |
| Mật khẩu file sao lưu không phải 12–128 ký tự, hoặc có ký tự xuống dòng | `INVALID_BACKUP_PASSWORD` | `Invalid` |
| Đang có một lần tải, kiểm tra hoặc nạp bản sao lưu khác | `BACKUP_ALREADY_RUNNING` | `Conflict` |
| Nạp bản sao lưu: sai mật khẩu file, file hỏng hoặc thiếu đuôi | `BACKUP_FILE_UNREADABLE` | `Invalid` |
| Nạp bản sao lưu: file không có phần cần nạp | `BACKUP_MODULE_NOT_IN_FILE` | `Invalid` |
| Nạp bản sao lưu: file khác phiên bản cấu trúc dữ liệu (trường hợp 47) | `BACKUP_SCHEMA_MISMATCH` | `Conflict` |
| Lệnh `import-backup` khi phần đó đã có dữ liệu | `BACKUP_MODULE_NOT_EMPTY` | `Conflict` |
| Nạp bản sao lưu: file của tiệm khác | `BACKUP_SHOP_MISMATCH` | `Conflict` |
| Nạp bản sao lưu: file không mới hơn, hoặc hệ thống vừa có dữ liệu mới | `BACKUP_NOT_NEWER` | `Conflict` |
| Nạp bản sao lưu: phần đó đã xoá dữ liệu thử sau khi tạo file | `BACKUP_BEFORE_TEST_DATA_RESET` | `Conflict` |
| Nạp bản sao lưu: gõ lại sai tên tiệm | `BACKUP_SHOP_NAME_WRONG` | `Invalid` |
| Nạp bản sao lưu: chờ 30 giây vẫn có máy đang ghi | `BACKUP_SYSTEM_BUSY` | `Conflict` |
| Máy khác ghi vào phần đang nạp (HTTP 503, để máy đó tự gửi lại) | `BACKUP_IMPORT_RUNNING` | Không qua `BusinessRuleKind` |
| Nạp bản sao lưu: hệ thống có tài khoản không khớp với file | `BACKUP_ACCOUNTS_MISMATCH` | `Conflict` |
| Lệnh `reset-test-data` hoặc tải bản sao lưu khi chưa chạy `init` | `SHOP_NOT_INITIALIZED` | `NotFound` |
| Lệnh `reset-test-data` khi còn người đăng nhập (mục 4.7 bước 5) | `OPEN_SESSIONS_EXIST` | `Conflict` |
| Lệnh `reset-test-data`, `import-backup` thiếu hoặc sai tên module (`car-wash`, `rental`; `import-backup` có thêm `all`) | `UNKNOWN_MODULE` | `Invalid` |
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
| Loại chi không có (M14, M20) | `EXPENSE_TYPE_NOT_FOUND` | `NotFound` |
| Tên loại chi trùng, không phân biệt hoa thường (M20) | `EXPENSE_TYPE_NAME_TAKEN` | `Conflict` |
| Tạo phiếu chi với loại chi đã ngừng dùng (M14) | `EXPENSE_TYPE_INACTIVE` | `Conflict` |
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
| Người không phải cấp cao nhất huỷ phiếu chuyển quỹ giữa hai khu trọ (17.2, 17.9) | `TRANSFER_BETWEEN_PROPERTIES` | `Forbidden` |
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
| Thanh toán lại đơn đang chờ xử lý (4.3 bước 1) | `ORDER_ALREADY_PENDING` | `Conflict` |
| Thanh toán lại đơn chờ đã bỏ (4.3 bước 1) | `PENDING_ORDER_DISCARDED` | `Conflict` |
| Đơn chờ đã được ghi hoặc bỏ | `PENDING_ORDER_ALREADY_RESOLVED` | `Conflict` |
| Lý do bỏ đơn chờ không phải 3–200 ký tự (M25) | `INVALID_DISCARD_REASON` | `Invalid` |
| Đơn ngoại tuyến có ghi nợ (mục 4.10) | `OFFLINE_DEBT_NOT_ALLOWED` | `Invalid` |
| Mã tạm không phải `T-<mã máy gửi>-...` | `INVALID_TEMPORARY_CODE` | `Invalid` |
| Ghi đơn chờ với giờ bán ở sau giờ máy chủ quá 1 phút (M25) | `SOLD_AT_IN_FUTURE` | `Invalid` |
| Đơn ngoại tuyến có giờ bán trước ngày bắt đầu của quỹ nhận tiền (mục 4.10 quy tắc 5, M25) | `SOLD_BEFORE_FUND_START` | `Invalid` |
| Thu ngân gửi đơn của người khác | `NOT_SELLER` | `Forbidden` |
| Số phải trả app gửi khác số máy chủ tính lại; kèm `amountDue` | `AMOUNT_MISMATCH` | `Conflict` |
| Mã lần thanh toán không phải UUID | `INVALID_PAYMENT_ATTEMPT_ID` | `Invalid` |
| Mã lần thanh toán đã dùng cho đơn khác (lỗi phía app) | `PAYMENT_ATTEMPT_REUSED` | `Conflict` |
| Hình thức hoặc quỹ nhận tiền không có, ngừng dùng hoặc sai loại (M06) | `PAYMENT_METHOD_UNAVAILABLE` | `Conflict` |
| Chuyển khoản mà không chọn tài khoản, hình thức không có tài khoản, tiệm chưa có tài khoản mặc định (M06) | `NO_RECEIVING_ACCOUNT` | `Invalid` |
| Huỷ hoá đơn đã huỷ (N33) | `ORDER_ALREADY_CANCELLED` | `Conflict` |
| Huỷ hoá đơn, Huỷ và tạo lại với đơn chưa thu tiền | `ORDER_NOT_COMPLETED` | `Conflict` |
| Gửi lại lần thanh toán của hoá đơn đã xoá (F54) | `INVOICE_DELETED` | `Conflict` |
| Xoá mục không có hoặc đã xoá (F54, PF26) | `DELETION_TARGET_NOT_FOUND` | `NotFound` |
| Mục không còn trong Thùng rác | `TRASH_ENTRY_NOT_FOUND` | `NotFound` |
| Khôi phục mục đã xoá quá 30 ngày | `TRASH_EXPIRED` | `Conflict` |
| Dữ liệu đổi sau khi xem bảng ảnh hưởng | `IMPACT_CHANGED` | `Conflict` |
| Tên hoặc mã gõ lại chưa đúng | `CONFIRMED_NAME_MISMATCH` | `Invalid` |
| Chủ tiệm, quản lý khu xoá mục đã có dữ liệu | `DELETION_FORBIDDEN` | `Forbidden` |
| Chưa xoá được, kèm `reason` nói việc phải làm trước | `NOT_DELETABLE` | `Conflict` |
| Chưa khôi phục được, kèm `reason` | `RESTORE_DEPENDENCY` | `Conflict` |

### Phòng trọ

| Khi nào | `code` | Loại |
|---|---|---|
| Khu không có, hoặc là khu của người khác (mục 17.2) | `PROPERTY_NOT_FOUND` | `NotFound` |
| Ghi vào khu đang bảo trì khi không phải cấp cao nhất | `PROPERTY_UNDER_MAINTENANCE` | `Forbidden` |
| Mã ngắn của khu trùng | `PROPERTY_CODE_TAKEN` | `Conflict` |
| Mã ngắn không phải 2–4 chữ cái không dấu | `INVALID_PROPERTY_CODE` | `Invalid` |
| Giá điện, giá nước ngoài 0–999.999.999 | `INVALID_ELECTRICITY_PRICE`, `INVALID_WATER_PRICE` | `Invalid` |
| Ngày lập hoá đơn không phải 1–28 hoặc cuối tháng | `INVALID_BILLING_DAY` | `Invalid` |
| Phòng không có trong khu | `ROOM_NOT_FOUND` | `NotFound` |
| Mã phòng trùng trong khu, không phân biệt hoa thường | `ROOM_CODE_TAKEN` | `Conflict` |
| Đổi trạng thái phòng đang thuê | `ROOM_OCCUPIED` | `Conflict` |
| Gõ lại mã khu chưa đúng (PF25) | `PROPERTY_CODE_MISMATCH` | `Invalid` |
| Huỷ phiếu chuyển tiền với khu đang trong Thùng rác (PF25) | `COUNTERPART_PROPERTY_DELETED` | `Conflict` |
| Mã phòng trống hoặc quá dài; giá thuê, số người tối đa sai | `INVALID_ROOM_CODE`, `INVALID_RENT`, `INVALID_MAX_OCCUPANTS` | `Invalid` |
| Phí dịch vụ không có trong khu | `SERVICE_FEE_NOT_FOUND` | `NotFound` |
| Chọn giá trị không có trong danh sách (cách tính nước, phí) | `INVALID_CHOICE` | `Invalid` |
| Giao khu cho người không phải chủ tiệm (D21) | `ACCOUNT_NOT_ASSIGNABLE` | `Conflict` |
| Hai máy cùng giao khu cho một người | `ACCOUNT_ALREADY_ASSIGNED` | `Conflict` |
| Khách thuê không có trong khu | `TENANT_NOT_FOUND` | `NotFound` |
| Ngày sinh ở tương lai hoặc trước 1900; số CCCD không phải 12 (hoặc 9) chữ số | `INVALID_BIRTH_DATE`, `INVALID_ID_NUMBER` | `Invalid` |
| Ảnh CCCD không phải JPEG, PNG, WebP; quá 2 MB (mục 17.8) | `INVALID_DOCUMENT_IMAGE`, `DOCUMENT_IMAGE_TOO_LARGE` | `Invalid` |
| Chưa có ảnh CCCD mặt này | `DOCUMENT_NOT_FOUND` | `NotFound` |
| Xoá ảnh CCCD khi khách còn ở phòng (mục 17.2) | `TENANT_IN_ROOM` | `Conflict` |
| Hợp đồng không có trong khu hoặc đã kết thúc | `LEASE_NOT_FOUND` | `NotFound` |
| Tạo hợp đồng cho phòng đang thuê hoặc đang sửa (PF02) | `ROOM_NOT_VACANT` | `Conflict` |
| Thiếu ngày vào, hoặc ngày hết hạn trước ngày vào | `INVALID_LEASE_DATES` | `Invalid` |
| Tiền cọc ngoài 0–999.999.999; số xe ngoài 0–99 | `INVALID_DEPOSIT`, `INVALID_VEHICLE_COUNT` | `Invalid` |
| Số người ngoài 1–99, hoặc ít hơn số khách đã ghi tên | `INVALID_OCCUPANT_COUNT` | `Invalid` |
| Chỉ số điện, nước trống, âm hoặc quá 1 chữ số lẻ (17.5 quy tắc 8) | `INVALID_METER_READING` | `Invalid` |
| Nhận cọc quá số ghi ở hợp đồng, hoặc sửa số cọc thấp hơn số đang giữ | `DEPOSIT_EXCEEDED` | `Conflict` |
| Ngày trả phòng trước ngày vào hoặc ở tương lai | `INVALID_MOVE_OUT_DATE` | `Invalid` |
| Trả phòng cho hợp đồng đã kết thúc | `LEASE_ALREADY_ENDED` | `Conflict` |
| Số tiền quyết toán (trả khách hoặc khách còn nợ) khác bản người dùng đã xem | `MOVE_OUT_AMOUNT_CHANGED` | `Conflict` |
| Huỷ trả phòng: đã huỷ rồi; phiếu trả cọc còn hiệu lực; phòng đã có hợp đồng mới (D26) | `MOVE_OUT_ALREADY_CANCELLED`, `DEPOSIT_REFUND_ACTIVE`, `ROOM_HAS_NEWER_LEASE` | `Conflict` |
| Huỷ phiếu nhận cọc khi cọc đã quyết toán | `DEPOSIT_SETTLED` | `Conflict` |
| Huỷ riêng phiếu trả lại tiền phòng, phải huỷ trả phòng (17.5 quy tắc 21) | `RENT_REFUND_OF_MOVE_OUT` | `Conflict` |
| Xoá hợp đồng tạo nhầm khi còn hoá đơn chưa huỷ (17.5 quy tắc 23a) | `LEASE_HAS_BILLS` | `Conflict` |
| Kỳ hoá đơn không phải tháng hợp lệ, hoặc ở tương lai | `INVALID_BILLING_PERIOD` | `Invalid` |
| Số mới nhỏ hơn số cũ mà không ghi thay đồng hồ (17.5 quy tắc 8, 9) | `METER_READING_DECREASED` | `Invalid` |
| Đổi chỉ số của kỳ đã có hoá đơn, hoặc kỳ sau đã có hoá đơn | `METER_READING_LOCKED` | `Conflict` |
| Sửa ngày vào, chỉ số lúc vào khi hợp đồng đã có hoá đơn | `LEASE_ALREADY_BILLED` | `Conflict` |
| Hoá đơn phòng không có trong khu | `BILL_NOT_FOUND` | `NotFound` |
| Huỷ, sửa hoá đơn phòng đã huỷ | `BILL_ALREADY_CANCELLED` | `Conflict` |
| Sửa khoản cộng, trừ trên bản hoá đơn cũ: máy khác vừa sửa | `BILL_CHANGED` | `Conflict` |
| Khoản cộng, trừ thiếu nội dung, sai số tiền, quá 20 khoản | `INVALID_BILL_ADJUSTMENT` | `Invalid` |
| Khoản trừ làm tổng hoá đơn âm (17.5 quy tắc 4) | `NEGATIVE_BILL_TOTAL` | `Invalid` |
| Khoản cộng, trừ làm tổng hoá đơn thấp hơn số đã thu | `BILL_TOTAL_BELOW_PAID` | `Conflict` |
| Huỷ hoá đơn phòng đã thu tiền (17.5 quy tắc 15) | `BILL_HAS_PAYMENTS` | `Conflict` |
| Huỷ riêng hoá đơn cuối, phải huỷ trả phòng | `FINAL_BILL` | `Conflict` |
| Huỷ hoá đơn khác của khách đã trả phòng (17.5 quy tắc 15) | `BILL_OF_ENDED_LEASE` | `Conflict` |
| Trả phòng khi đã có hoá đơn của tháng sau ngày trả (17.5 quy tắc 17a) | `MOVE_OUT_MONTH_BILLED` | `Conflict` |
| Thu tiền phòng quá tổng còn nợ của hợp đồng (17.5 quy tắc 14); cùng mã với thu nợ của rửa xe | `DEBT_EXCEEDED` | `Conflict` |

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
| Xoá dữ liệu thử (lệnh `reset-test-data`, mục 4.7 bước 5); ghi trên thông tin tiệm, kèm số dòng đã xoá | `RESET_TEST_DATA` (rửa xe), `RESET_RENTAL_TEST_DATA` (phòng trọ) |
| Tải bản sao lưu (M26); ghi trên thông tin tiệm, mỗi phần một dòng | `DOWNLOAD_CAR_WASH_BACKUP`, `DOWNLOAD_RENTAL_BACKUP` |
| Nạp bản sao lưu; ghi trên thông tin tiệm, mỗi phần một dòng, kèm giờ tạo file và số bản ghi | `IMPORT_CAR_WASH_BACKUP`, `IMPORT_RENTAL_BACKUP` |
| Lần nạp bản sao lưu bị từ chối, kèm lý do | `REJECT_CAR_WASH_BACKUP_IMPORT`, `REJECT_RENTAL_BACKUP_IMPORT` |
| Sửa họ tên, vai trò người dùng (M20) | `UPDATE_USER` |
| Khoá người dùng (M20) | `LOCK_USER` |
| Mở khoá người dùng (M20) | `UNLOCK_USER` |
| Thêm danh mục (M10) | `CREATE_CATEGORY` |
| Đổi tên, chuyển danh mục cha, ẩn, hiện danh mục (M10) | `UPDATE_CATEGORY` |
| Đưa danh mục lên trên hoặc xuống dưới một bậc trong nhóm cùng cha (M10, T32) | `REORDER_CATEGORY` |
| Xoá danh mục trước khi có Thùng rác, chỉ còn ở nhật ký cũ | `DELETE_CATEGORY` |
| Thêm hàng hoá (M11) | `CREATE_PRODUCT` |
| Sửa hàng hoá, ngừng bán, bán lại (M11) | `UPDATE_PRODUCT` |
| Xoá hàng hoá trước khi có Thùng rác, chỉ còn ở nhật ký cũ | `DELETE_PRODUCT` |
| Thêm tài khoản nhận tiền (M13) | `CREATE_FUND` |
| Sửa, đặt mặc định, ngừng dùng, dùng lại tài khoản; sửa số dư ban đầu, ngày bắt đầu của quỹ (M13, F28) | `UPDATE_FUND` |
| Thêm hình thức thanh toán (M20) | `CREATE_PAYMENT_METHOD` |
| Sửa, ngừng dùng, dùng lại hình thức thanh toán (M20) | `UPDATE_PAYMENT_METHOD` |
| Thêm loại chi (M14, M20, F52) | `CREATE_EXPENSE_TYPE` |
| Đổi tên, ngừng dùng, dùng lại loại chi (M20, F52) | `UPDATE_EXPENSE_TYPE` |
| Tạo phiếu thu, chi, chuyển quỹ tay (M14, F27) | `CREATE_FUND_ENTRY` |
| Huỷ phiếu quỹ tay; chuyển quỹ huỷ cả hai đầu (M14, F27) | `CANCEL_FUND_ENTRY` |
| Thêm khách hàng (M21, M06) | `CREATE_CUSTOMER` |
| Sửa khách, cho phép nợ, bỏ cho phép nợ, ngừng dùng, dùng lại (M21) | `UPDATE_CUSTOMER` |
| Huỷ đơn lưu tạm (4.4) | `CANCEL_DRAFT_ORDER` |
| Huỷ hoá đơn (4.4, F36) | `CANCEL_INVOICE` |
| Xoá, khôi phục tài khoản (F54, PF26) | `DELETE_USER`, `RESTORE_USER` |
| Xoá vào Thùng rác, khôi phục, xoá hẳn (F54, PF26); tự xoá hẳn sau 30 ngày thì người làm là hệ thống | `MOVE_TO_TRASH`, `RESTORE_FROM_TRASH`, `PURGE_FROM_TRASH` |
| Huỷ và tạo lại: ghi trên hoá đơn cũ, kèm id đơn mới (4.4) | `RECREATE_INVOICE` |
| Ghi nợ khi thanh toán: ghi trên hoá đơn, kèm khách và số nợ (M06, mục 11.5) | `RECORD_DEBT` |
| Đơn bán lúc mất mạng có hàng khác giá hiện tại: ghi trên hoá đơn (mục 4.10) | `OFFLINE_PRICE_DIFFERS` |
| Ghi đơn chờ xử lý thành hoá đơn (M25) | `RECORD_PENDING_ORDER` |
| Bỏ đơn chờ xử lý (M25) | `DISCARD_PENDING_ORDER` |
| Thu nợ (M22, mục 11.5) | `CREATE_DEBT_RECEIPT` |
| Huỷ phiếu thu nợ (M22, mục 11.5) | `CANCEL_DEBT_RECEIPT` |
| Lưu phiếu kho (M24, mục 11.5) | `CREATE_STOCK_DOCUMENT` |
| Huỷ phiếu nhập (M24, mục 11.5) | `CANCEL_STOCK_DOCUMENT` |

Nhật ký phòng trọ (`rental.audit_logs.action`) dùng lại `CREATE_USER`, `UPDATE_USER`, `LOCK_USER`, `UNLOCK_USER`, `RESET_PASSWORD` và có thêm:

| Việc | `action` |
|---|---|
| Thêm khu, sửa cài đặt khu | `CREATE_PROPERTY`, `UPDATE_PROPERTY` |
| Bật, tắt bảo trì khu | `START_MAINTENANCE`, `END_MAINTENANCE` |
| Xoá hẳn khu cùng mọi số liệu, kể cả khi hết hạn Thùng rác (PF25) | `DELETE_PROPERTY` |
| Chuyển khu vào Thùng rác, khôi phục khu (PF25) | `TRASH_PROPERTY`, `RESTORE_PROPERTY` |
| Thêm, sửa phòng; xoá, khôi phục chỉ còn ở nhật ký cũ | `CREATE_ROOM`, `UPDATE_ROOM`, `DELETE_ROOM`, `RESTORE_ROOM` |
| Thêm, sửa quỹ; tạo, huỷ phiếu quỹ: dùng tên như rửa xe. Chuyển giữa hai khu ghi ở nhật ký của cả hai, không ghi tên khu kia | `CREATE_FUND`, `UPDATE_FUND`, `CREATE_FUND_ENTRY`, `CANCEL_FUND_ENTRY` |
| Thêm, sửa phí dịch vụ | `CREATE_SERVICE_FEE`, `UPDATE_SERVICE_FEE` |
| Thêm, sửa khách thuê (không ghi số CCCD); lưu, xoá ảnh CCCD; bỏ tên người ở cùng | `CREATE_TENANT`, `UPDATE_TENANT`, `SAVE_TENANT_DOCUMENT`, `DELETE_TENANT_DOCUMENTS`, `REMOVE_OCCUPANT` |
| Tạo, sửa hợp đồng | `CREATE_LEASE`, `UPDATE_LEASE` |
| Trả phòng, huỷ trả phòng | `MOVE_OUT`, `CANCEL_MOVE_OUT` |
| Xoá hợp đồng tạo nhầm | `CANCEL_LEASE` |
| Tạo hoá đơn phòng (kèm chỉ số), sửa khoản cộng trừ, huỷ | `CREATE_BILL`, `UPDATE_BILL`, `CANCEL_BILL` |
| Giao khu, bỏ giao khu. Đổi khu ghi bỏ giao ở khu cũ, giao ở khu mới | `ASSIGN_PROPERTY`, `UNASSIGN_PROPERTY` |

## Giá trị enum

Dùng chung cho cơ sở dữ liệu và JSON.

| Tài liệu | Trong code |
|---|---|
| CHU_TIEM, THU_NGAN | `OWNER`, `CASHIER` |
| Cấp cao nhất, Quản trị, Quản lý khu (vai trò, mục 2.1, 17.2) | `SUPER_ADMIN`, `ADMINISTRATOR`, `PROPERTY_MANAGER` |
| HOAT_DONG, KHOA | `ACTIVE`, `LOCKED` |
| DANG_BAN, NGUNG_BAN | `ON_SALE`, `DISCONTINUED` |
| LUU_TAM, HOAN_TAT, DA_HUY (đơn) | `DRAFT`, `COMPLETED`, `CANCELLED` |
| VND, PHAN_TRAM, GIA_MOI | `AMOUNT`, `PERCENT`, `NEW_PRICE` |
| TIEN_MAT, CHUYEN_KHOAN (hình thức) | `CASH`, `BANK_TRANSFER` |
| TIEN_MAT, TAI_KHOAN (quỹ) | `CASH`, `BANK_ACCOUNT` |
| THU, CHI | `IN`, `OUT` |
| BAN_HANG, THU_NO, HOAN_TIEN, NHAP_HANG | `SALE`, `DEBT_COLLECTION`, `REFUND`, `STOCK_PURCHASE` |
| CHI_PHI (phiếu chi của quỹ khu, mục 17.9) | `EXPENSE` |
| THU_KHAC, CHI_KHAC, CHUYEN_QUY | `OTHER_IN`, `OTHER_OUT`, `FUND_TRANSFER` |
| HIEU_LUC, DA_HUY (phiếu) | `ACTIVE`, `CANCELLED` |
| NHAP, KIEM_KHO, TON_DAU | `PURCHASE`, `STOCKTAKE`, `OPENING` |
| BAN, HUY_BAN, HUY_NHAP | `SALE`, `SALE_CANCELLED`, `PURCHASE_CANCELLED` |
| CHO, DA_GHI, DA_BO | `WAITING`, `RECORDED`, `DISCARDED` |
| RUA_XE | `CAR_WASH` |
| NGUOI_DUNG, ADMIN, HE_THONG (nguồn nhật ký) | `USER`, `ADMIN`, `SYSTEM` |
| CU_NHAT_TRUOC, MOT_HOA_DON (cách trừ khi thu nợ) | `OLDEST_FIRST`, `SINGLE_INVOICE` |
| THEO_KHOI, THEO_NGUOI, KHOAN (cách tính nước) | `PER_CUBIC_METER`, `PER_PERSON`, `PER_ROOM` |
| THEO_PHONG, THEO_NGUOI, THEO_XE (cách tính phí) | `PER_ROOM`, `PER_PERSON`, `PER_VEHICLE` |
| NHAN_COC, THU_TIEN_PHONG, TRA_COC, TRA_LAI_TIEN_PHONG (phiếu của quỹ khu) | `DEPOSIT_IN`, `RENT_IN`, `DEPOSIT_OUT`, `RENT_OUT` |
| TRUOC, SAU (mặt CCCD) | `FRONT`, `BACK` |
| Đang hiệu lực, Đã kết thúc, Đã xoá (hợp đồng) | `ACTIVE`, `ENDED`, `CANCELLED` |
| NHAN_PHONG, DINH_KY, TRA_PHONG (lần chốt chỉ số) | `MOVE_IN`, `PERIODIC`, `MOVE_OUT` |
| PHONG, DIEN, NUOC, DICH_VU, CONG, TRU (dòng hoá đơn phòng) | `RENT`, `ELECTRICITY`, `WATER`, `SERVICE`, `ADDITION`, `DEDUCTION` |
| Đơn vị của dòng hoá đơn phòng: ngày ở, kWh, m³, người, xe, phòng | `DAY`, `KILOWATT_HOUR`, `CUBIC_METER`, `PERSON`, `VEHICLE`, `ROOM` |
| TRONG, DANG_THUE, DANG_SUA (phòng) | `VACANT`, `OCCUPIED`, `UNDER_REPAIR` |
| Loại mục xoá được ở rửa xe (F54) | `INVOICE`, `DRAFT_ORDER`, `CUSTOMER`, `DEBT_RECEIPT`, `FUND_ENTRY`, `STOCK_DOCUMENT`, `PRODUCT`, `CATEGORY`, `FUND`, `PAYMENT_METHOD`, `EXPENSE_TYPE` |
| Loại mục xoá được ở khu trọ (PF26) | `ROOM`, `TENANT`, `BILL`, `FUND_ENTRY`, `FUND`, `SERVICE_FEE` |

Giữ nguyên mã người dùng thấy: DH, HD, SP, PT, PC, CQ, TN, NK, KK, TD, TB.

## Cột của từng bảng

Cột trong cơ sở dữ liệu viết snake_case; thuộc tính C# là bản PascalCase của cùng tên (`payment_attempt_id` → `PaymentAttemptId`). Ý nghĩa, kiểu, ràng buộc theo mục 9.3.

**Cột chung:** `id` (`bigint identity`), `created_at` (`tao_luc`). Bảng sửa được có thêm `updated_at` (`sua_luc`). Bảng chỉ thêm không có `updated_at`: `audit_logs`, `stock_movements`, `payments`, `debt_allocations`, `stock_document_lines`, `bill_allocations`, `purged_rows`.

**Cùng nghĩa thì cùng tên ở mọi bảng:**

| Tài liệu | Cột |
|---|---|
| ten | `name` |
| ma (mã người dùng thấy: SP, TN, NK, TB...) | `code` |
| loai | `kind` |
| trang_thai | `status` |
| thu_tu | `sort_order` |
| dang_dung | `is_active` |
| xoa_luc | `deleted_at` (lúc vào Thùng rác, trống là chưa xoá) |
| nguoi_xoa_id | `deleted_by_id` (người bấm xoá) |
| lan_xoa_id | `trash_entry_id` (lần xoá đang giữ dòng này trong Thùng rác, trống là chưa xoá) |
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
| `fund_entries` | ma_phieu → `code`; chieu → `direction`; noi_dung → `description`; khoan_thanh_toan_id → `payment_id`; phieu_thu_no_id → `debt_receipt_id`; phan_bo_thu_no_id → `debt_allocation_id`; phieu_kho_id → `stock_document_id`; loai_chi_id → `expense_type_id` |
| `customers` | cho_phep_no → `can_owe_debt` |
| `debt_receipts` | cach_tru → `allocation_mode` |
| `stock_documents` | nha_cung_cap → `supplier_name`; tong_tien → `total_amount` |
| `stock_document_lines` | so_luong → `quantity`; ton_so → `book_quantity` |
| `stock_movements` | so_luong → `quantity`; ton_sau → `stock_quantity_after`; gia_von_sau → `cost_price_after` |
| `trash_entries` | muc_id → `entity_id`; xoa_han_luc → `purged_at` (đã xoá hẳn, chỉ còn giữ tên cho phiếu cũ) |
| `purged_rows` | ten_bang → `table_name`; dong_id → `row_id`; gio_tao_dong → `row_created_at` |
| `pending_orders` | ma_lan_thanh_toan → `payment_attempt_id`; ma_chong_trung → `client_order_id`; ma_tam → `temporary_code`; nguoi_ban_id → `seller_id`; nguoi_gui_id → `sender_id`; tien_thuc_giu → `amount_kept`; tien_may_chu_tinh → `server_amount_due`; noi_dung → `payload`; ly_do_vuong → `block_reason`; nguoi_xu_ly_id → `resolved_by_id`; xu_ly_luc → `resolved_at` |
| `audit_logs` | nguon → `actor_type`; hanh_dong → `action`; doi_tuong, doi_tuong_id → `entity_type`, `entity_id`; truoc, sau → `old_values`, `new_values` |

**Cột riêng của bảng phòng trọ** (schema `rental`; FK tới khu là `property_id`):

| Bảng | Tài liệu → cột |
|---|---|
| `properties` | dia_chi → `address`; gia_dien → `electricity_price`; cach_tinh_nuoc → `water_pricing`; gia_nuoc → `water_price`; ngay_lam_hoa_don → `billing_day` (trống là ngày cuối tháng); dang_bao_tri → `under_maintenance_since` (lúc bật, trống là không bảo trì) |
| `rooms` | tầng hoặc dãy (bản thiết kế PM05) → `floor_or_wing`; gia_thue → `rent`; so_nguoi_toi_da → `max_occupants` |
| `service_fees` | cach_tinh → `basis` |
| `funds` | Như `funds` của rửa xe, không có `is_default` |
| `fund_entries` | Như `fund_entries` của rửa xe; phieu_doi_ung_id → `counterpart_entry_id` (đầu kia của lần chuyển quỹ); hợp đồng của phiếu nhận cọc, thu tiền phòng → `lease_id` |
| `tenants` | ho_ten → `full_name`; ngày sinh (bản thiết kế PM06) → `birth_date`; so_cccd → `id_number` |
| `tenant_documents` | mat → `side`; noi_dung → `content`; kieu_anh → `content_type` (kich_thuoc không lưu, đọc bằng `octet_length`) |
| `leases` | khach_chinh_id → `main_tenant_id`; ngay_vao → `start_date`; ngay_het_han → `end_date`; ngay_tra → `move_out_date`; mã chống trùng của lần trả phòng → `move_out_key`; gia_thue → `rent`; tien_coc → `deposit_amount`; số người (bản thiết kế PM07) → `occupant_count`; so_xe → `vehicle_count` |
| `meter_readings` | ky → `period` (ngày đầu tháng, trống khi nhận phòng, trả phòng); ngay_chot → `read_on`; dien → `electricity_reading`; nuoc → `water_reading`; so_cuoi_dong_ho_cu, so_dau_dong_ho_moi → `electricity_old_meter_final`, `electricity_new_meter_start`, `water_old_meter_final`, `water_new_meter_start` (la_thay_dong_ho suy ra từ đó, không lưu) |
| `bills` | ky → `period` (ngày đầu tháng); tong → `total_amount`; lần chốt chỉ số → `meter_reading_id`; hoá đơn tháng được hoá đơn cuối thay → `replaced_bill_id` |
| `bill_lines` | mo_ta → `description`; so_luong → `quantity`; đơn vị → `unit`; bản chụp chỉ số → `previous_reading`, `current_reading`, `old_meter_final`, `new_meter_start` |
| `deposit_deductions` | hop_dong_id → `lease_id`; so_tien → `amount` |
| `bill_allocations` | giao_dich_id → `fund_entry_id`; tru_coc_id → `deposit_deduction_id` (đúng một trong hai); hoa_don_id → `bill_id`; so_tien → `amount` |
