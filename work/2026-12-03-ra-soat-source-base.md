# Rà soát thiết kế source base

03/12/2026 · Trạng thái: **đã sửa 20 điểm vào thiết kế** (04/12/2026); phần cần công cụ và PostgreSQL thật thì làm ở bước 1–4. Đối tượng: [đề xuất cấu trúc](2026-12-03-de-xuat-cau-truc-solution.md), `.claude/CLAUDE.md` và đề xuất frontend (chưa ghi vào file). Người rà: `system-architect`; các điểm mức cao đã đối chiếu với tài liệu. Chưa có code, nên chưa điểm nào được chạy thử.

**Kết luận:** khung 4 lớp đúng chiều, giữ nguyên. Cần sửa điểm 1–7 trước khi chốt K1b và K4.

## Mức cao

| # | Vấn đề | Cách sửa |
|---|---|---|
| 1 | Lỗi nghiệp vụ luôn rollback, nên đăng nhập sai không tăng được `so_lan_sai`, không bao giờ khoá tạm | Ném lỗi = không lưu gì. Từ chối mà vẫn phải lưu (đăng nhập sai, đơn vào Chờ xử lý) thì trả kết quả và commit. Khoá dòng người dùng khi đếm |
| 2 | Vòng `Sales` ↔ `OfflineSync`: thanh toán phải đọc đơn chờ (4.3 bước 1) | Bỏ module `OfflineSync` ở backend; đưa `PendingOrder` và hai handler vào `Sales`. Thêm `Sales → Auth` (chỉ đọc) |
| 3 | Vòng `Catalog` ↔ `Inventory`: M11 cho nhập giá vốn, bật/tắt theo dõi kho. Table splitting không gỡ được | Một entity `Product` trong `Catalog`, có `SetManualCostPrice`, `EnableStockTracking`, `DisableStockTracking`, `ApplyStockChange`. Chỉ `Inventory.StockLedger` gọi `ApplyStockChange`, kèm `StockMovement`. M11 cũng khoá dòng sản phẩm |
| 4 | Lý do vướng ở 4.10 quy tắc 5 (lệch tiền, quỹ ngừng dùng...) chỉ lộ ra khi đang ghi | Tách `CheckoutPolicy` (bước 1–6) → `InvoiceCalculator` (hàm thuần, trả `InvoiceDraft` hoặc lý do) → `InvoiceWriter` (chỉ ghi). Nợ gửi lên phải bằng nợ tính lại (NT17) |
| 5 | Khoá mã lần thanh toán không chặn hai yêu cầu cùng đơn mới nhưng khác mã; đơn chờ chưa được khoá | Thứ tự mới: `ClientOrderId` (advisory lock) → `PendingOrder` → đơn theo id → khách → sản phẩm theo id → bộ đếm theo thứ tự loại mã cố định. Lưu tạm và xử lý đơn vướng cũng lấy khoá đầu |
| 6 | Chống trùng chỉ thiết kế cho thanh toán; NT19 gồm cả thu nợ, phiếu kho, phiếu quỹ | Mọi use case có mã chống trùng: khoá mã → tìm kết quả cũ → có thì trả về. Khi đó chỉ retry deadlock. Transaction lồng nhau phải báo lỗi |
| 7 | Chưa rõ ai gọi `SaveChanges`, trong khi giao dịch quỹ, biến động kho, nhật ký cần id của đơn | `IUnitOfWork` có `RunInTransactionAsync` và `SaveChangesAsync` (lấy id giữa chừng, chưa commit). Repository không tự lưu |

## Mức trung bình

| # | Vấn đề | Cách sửa |
|---|---|---|
| 8 | Thu nợ phải khoá đơn, dễ thành vòng; chưa phân chủ đủ 21 bảng | Một `IRowLocks` trong `Abstractions`. Thu nợ: khoá đơn theo id → khoá khách → đọc lại số nợ → chia. Thêm bảng "module nào sở hữu bảng nào" |
| 9 | Khung `CheckoutHandler` gộp "gửi lại" với "từ chối", khoá khách khi không cần | Quyết định gồm `Proceed`, `Replay`, `Reject`. Chỉ khoá khách khi ghi nợ |
| 10 | Chưa có nơi đổi lỗi thành 403, 404, 409 | `BusinessRuleException` có `Code` và `Kind`; `Api` đổi ở một chỗ. Ràng buộc PostgreSQL đã biết đổi thành lỗi này, lạ thì 500 |
| 11 | Luật chiều module không áp dụng được ở `Infrastructure` | Chỉ áp dụng cho `Domain` và `Application` |
| 12 | `Suppliers` vẽ ngược chiều | Bên phải ghi trong cùng transaction là bên được gọi: `Inventory → Suppliers → Cashbook` |
| 13 | Nhiều tầng chỉ chuyển tiếp | Endpoint đọc gọi thẳng interface truy vấn nếu quyền chỉ theo vai trò. CRUD đơn giản dùng một lớp, ví dụ `CategoryService`. Không chép DTO hai lần |
| 14 | `CLAUDE.md` mâu thuẫn: tên bảng theo 9.3 và "chưa chốt"; enum tiếng Anh và 9.3 tiếng Việt; bắt sửa tài liệu trong khi phạm vi không gồm việc đó | Sửa lời; K8 thêm giá trị enum lưu trong DB |
| 15 | Frontend: `application` gọi thẳng `infrastructure` trái với hàng chờ nhận phần phụ thuộc từ ngoài | Ở `sales`, `offline-sync`: `infrastructure → application, domain`; một file nối lắp phần thật |
| 16 | Nhiều feature có thể cùng mở IndexedDB với phiên bản khác nhau, gây kẹt đơn chờ | Chỉ `src/storage/` mở và nâng cấp. `sales`, `auth` dùng `offline-sync` qua `index.ts`, không ngược lại. Chỉ `calculations/` tính tiền |
| 17 | Nhiều quy tắc nên để máy kiểm tra | BannedApiAnalyzers, ESLint, Prettier, `TreatWarningsAsErrors`, test quét JSON của thu ngân. Có công cụ rồi thì rút gọn `CLAUDE.md`. Bảng từ vựng chuyển sang file cố định |

## Mức thấp

| # | Vấn đề | Cách sửa |
|---|---|---|
| 18 | Ba project test hơi nhiều | Gộp test kiến trúc vào `UnitTests`, còn hai. Handler thử với PostgreSQL thật |
| 19 | Giai đoạn 1 thiếu bước vỏ React; Docker cần sớm hơn; chưa rõ nơi đặt lệnh quản trị | Thêm bước vỏ React trước M01. Test PostgreSQL từ bước 2. Lệnh ở `CarWash.Api/Commands` |
| 20 | Lọc `BusinessLine` tay ở từng truy vấn dễ quên | Chỉ khai `CAR_WASH`; lọc chung bằng `HasQueryFilter`; một test chèn dữ liệu mảng giả |

## Cần thử với PostgreSQL thật trước bước 3

- Hai lần thanh toán cùng một đơn mới; Lưu tạm song song Hoàn tất.
- Deadlock rồi chạy lại: EF Core có thể bọc lỗi, phải dò `InnerException`.

## Câu hỏi nghiệp vụ, trước giai đoạn 2

Thu ngân gửi lại thanh toán sang hôm sau: mục 4.3 nói trả hoá đơn cũ, bảng 2.2 không cho thu ngân xem hoá đơn ngày khác. Khuyến nghị: chỉ trả mã HD, trạng thái và số tiền cho đúng người bán.

## Skill đã xem

- Nên cài: `wondelai/skills@clean-architecture`. Chờ người dùng đồng ý.
- Chỉ tham khảo: `feature-sliced/skills@feature-sliced-design`.
- Không cài: `wshobson/agents@architecture-patterns` (thiên về microservices, test trong bộ nhớ).
