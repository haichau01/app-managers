# App quản lý rửa xe

PWA bán hàng và quản lý cho một tiệm rửa xe: đơn hàng, thanh toán, công nợ, kho, sổ quỹ, báo cáo. Hai vai trò: chủ tiệm và thu ngân. Dùng chính trên điện thoại, bán được khi mất mạng. Máy chủ ban đầu là máy cá nhân Windows tại tiệm, sau có thể lên VPS.

Trả lời, viết tài liệu và chữ trên giao diện bằng tiếng Việt, câu ngắn, dễ hiểu với người không chuyên.

## Bắt đầu một việc

1. Đọc `docs/ghi-chep/PROGRESS.md` để biết giai đoạn và việc tiếp theo.
2. Tra "Tìm nhanh" trong `docs/design/README.md`, chỉ đọc mục liên quan. Không đọc hết tài liệu.
3. Xác định mã yêu cầu (F), màn hình (M) và nghiệm thu (NT, TC) của việc đó.

| Cần biết | Mục | File trong `docs/design/` |
|---|---|---|
| Phạm vi, phân quyền, luồng | 1–4 | `01-overview-and-business-flows.md` |
| Yêu cầu, nghiệm thu, công thức | 5–6 | `02-requirements-and-calculations.md` |
| Màn hình, giao diện | 7–8 | `03-screens-and-ui.md` |
| Bảng dữ liệu, mẫu báo cáo | 9–10 | `04-data-and-reports.md` |
| Chất lượng, trường hợp đặc biệt, giai đoạn, câu hỏi mở | 11–15 | `05-quality-and-plan.md` |
| Công nghệ, điểm dễ sai, triển khai | 16 | `06-technology-and-deployment.md` |

- Tài liệu thiết kế ở `docs/design/` là chuẩn (bản cũ `tai-lieu-thiet-ke/` chỉ để tra, không sửa), ưu tiên hơn skill và thói quen chung.
- Nhãn `[YC]` là yêu cầu của chủ tiệm: không tự đổi. `[ĐX]` là đề xuất: muốn đổi thì nêu lý do và hỏi.
- Tài liệu thiếu hoặc mâu thuẫn về tiền, nợ, quỹ, kho, quyền: hỏi người dùng, không tự đặt quy tắc.
- Chỉ làm phần thuộc giai đoạn hiện tại (mục 13.1) và trong phạm vi mục 1.8. Không làm trước tính năng của bản sau.

## Công nghệ

- Backend: C#, ASP.NET Core Web API, .NET 10, EF Core. Cơ sở dữ liệu: PostgreSQL 17.
- Frontend: React, TypeScript, Vite, PWA. Backend phục vụ luôn file React đã build, không cần CORS.
- Đóng gói: Docker Compose, container Linux. Một ứng dụng, một cơ sở dữ liệu.
- Không thêm microservices, message broker, Redis, JWT hay CORS.
- Thêm thư viện: nêu lý do, kiểm tra giấy phép thương mại và còn được bảo trì.

Dự án tên `app-managers`, solution `AppManagers` `[YC]`. App chạy chính là `AppManagers.Host`; phần chung (đăng nhập, cài đặt) ở `AppManagers.Shared` và `AppManagers.Infrastructure`. Rửa xe là module `CarWash` có bộ project riêng `[YC]`, API ở `/api/car-wash/...`. Phần chung không tham chiếu module.

Backend theo Clean Architecture `[YC]`: `CarWash.Api` → `Application` → `Domain`; `Infrastructure` → `Application`, `Domain`; `Host` chỉ dùng các project `Infrastructure` ở `Program.cs` và lệnh `migrate`; `Host` tham chiếu mọi project chạy được để bản build đủ DLL, nhưng không dùng kiểu của `Application`, `Domain`. Không dùng: MediatR, AutoMapper, `IRepository<T>` chung, Specification, sự kiện cho tiền, nợ, quỹ, kho, `FundLedger`, kiểu bọc `Money`/`Quantity`/`Percent`, id có kiểu riêng, transaction tự động qua filter hay decorator, mẫu State mỗi trạng thái một lớp, lớp handler cơ sở chung. Tạo thêm phần nào thì ghi vào đây cấu trúc thư mục và các lệnh **đã chạy thử được**.

### Cấu trúc hiện có

```text
AppManagers.slnx  global.json            # global.json ghim SDK 10.0.404 và chọn Microsoft.Testing.Platform
Dockerfile                               # React + backend thành một image; chạy bằng người dùng `app`, cổng 8080
compose.yml  .env.example                # bộ THỬ `app-managers-dev`: db (127.0.0.1:54321), app, Caddy (https 8443), migrate (profile tools); bí mật trong `.env`
render.yaml                              # bản demo trên Render: một dịch vụ Docker, DB Neon; chuỗi kết nối nhập ở trang Render
dotnet-tools.json                        # dotnet-ef 10.0.15; `dotnet tool restore`
scripts/add-migration.ps1                # cách duy nhất tạo migration: luôn dựng model từ Host, không kết nối DB
scripts/seed-demo-data.mjs               # dữ liệu mẫu cho bộ thử, chỉ qua API (Node, không cần gói)
scripts/new-shop-certificate.ps1         # chứng chỉ HTTPS bộ thật (16.3): chứng chỉ gốc chỉ ký IP nội bộ, chứng chỉ máy chủ 800 ngày
deploy/Caddyfile.dev                     # HTTPS bằng chứng chỉ Caddy tự cấp cho localhost và LAN_IP
deploy/postgres/initdb/                  # tạo tài khoản ít quyền `app_managers_app` khi DB mới
deploy/postgres/Dockerfile, backup/       # image `app-managers-db` của bộ thật: postgres:17-trixie + WAL-G (sha256 ghim); `backup-loop` báo healthchecks, bản đầy đủ mỗi đêm giữ 30 bản; `restore-backup` chỉ khôi phục vào thư mục trống
deploy/prod/                             # bộ THẬT `app-managers-prod` (compose, Caddyfile, .env.example): chép ra thư mục ngoài repo theo docs/guides/install-shop-pc.md, không chạy trong repo
README.md  CHANGELOG.md  docs/           # tài liệu bàn giao: guides/ (cài, vận hành), user-guides/ (theo vai trò), design/ (thiết kế chuẩn, glossary.md có test đọc), acceptance/, mockups/, code-conventions.md. Đổi cấu hình, lệnh, màn hình thì sửa cùng lúc; không ghi tiến độ, tên máy, địa chỉ thật
deploy/vps/                              # phần khác khi bộ thật chạy trên VPS: compose.vps.yml chồng lên deploy/prod/compose.yml, Caddyfile xin chứng chỉ Let's Encrypt cho IP công cộng hoặc tên miền (`SITE_ADDRESS`); compose.trial.yml là bản chạy thử không sao lưu, volume `app-managers-trial-db`; theo docs/guides/install-vps.md
backend/
├─ Directory.Build.props                 # net10.0, cảnh báo là lỗi, tắt tham chiếu bắc cầu
├─ Directory.Packages.props              # phiên bản mọi gói NuGet
├─ BannedSymbols.txt                     # RS0030: cấm Math.Round, decimal.Round, Floor, Ceiling, Truncate, Convert.ToInt64(decimal)...; cấm `GetTableName`, `GetSchemaQualifiedTableName` (dùng `DatabaseTables`)
├─ src/
│  ├─ AppManagers.Analyzers/             # AM0001: cấm double, float; AM0002: cấm ép decimal sang số nguyên; gắn vào mọi project
│  ├─ AppManagers.Host/                  # Program.cs; SharedUseCasesSetup: đăng ký use case phần chung; Auth/: cookie phiên, quyền mặc định phải đăng nhập, API `/api/auth`, `/api/users` (M20); Settings/: `/api/settings` (tên tiệm cho M01 mở, còn lại chỉ chủ tiệm); Records/: `/api/audit-logs`; Backup/: `/api/backups` tải, so, nạp bản sao lưu, chỉ cấp cao nhất (M26), `BackupImportBlocking` trả 503 cho yêu cầu ghi trong lúc nạp, `BackupUpload` đọc multipart theo luồng; Api/: tuỳ chọn JSON (enum chữ hoa, không nhận số; decimal là chuỗi, K5; giờ nhận vào đổi sang UTC); Commands/: lệnh `migrate`, `init`, `create-super-admin`, `reset-password`, `import-backup`, `reset-test-data` (chạy bằng tài khoản chủ DB); Security/: header bảo mật, kiểm tra `Origin`, `AllowedHostsGuard` (ngoài Development không khởi động khi `AllowedHosts` là `*`); Database/: tên chuỗi kết nối; Errors/: ProblemDetails có `code`; Frontend/: phục vụ React; ReverseProxy/: chỉ tin Caddy
│  ├─ AppManagers.Shared/                # Common/: MoneyRounding (nơi duy nhất làm tròn tiền), `IdempotencyCheck` chống ghi trùng phiếu cho mọi module, VietnamClock, DiacriticsRemover, BusinessRuleException; Abstractions/: IUnitOfWork, IRowLocks, ICodeGenerator, IAuditLogger, ICurrentUser, IInitialDataSeeder, ITestDataEraser (module tự xoá dữ liệu thử, CarWash ở `CarWashTestDataEraser`, Rental ở `RentalTestDataEraser`); Auth/AuthorizationPolicies (tên chính sách Owner, `CarWashUsers` đặt một lần cho nhóm `/api/car-wash`), Auth/SessionClaimTypes (claim id phiên, module đọc để tìm thiết bị); Records/: nhật ký và truy vấn nhật ký; Backup/: `BackupDownloadService` tải bản sao lưu (F50), `BackupImportService` kiểm tra và nạp (F51), `BackupImportGate` chặn ghi trong lúc nạp; Auth/ (Application/: đăng nhập, phiên, mật khẩu, quản lý người dùng, `UserAdministrationScope` phạm vi M20 (chỉ tài khoản của tiệm, ai tạo được vai trò nào), `UserAdministrationLocks` khoá người thao tác và mọi chủ tiệm trước khi khoá, hạ vai trò), Settings/ (Domain/, Application/: ShopInitializer, TestDataReset, ShopSettingsService)
│  ├─ AppManagers.Infrastructure/        # Persistence/: AppDbContext, `DatabaseTables` (nơi duy nhất đọc tên bảng: `QualifiedName` ra `"schema"."bảng"` để ghép SQL, gốc tên ràng buộc có schema), DatabaseMigrator (cấp quyền mọi schema của model, kèm quyền mặc định), UnitOfWork (đổi ràng buộc đã đăng ký `KnownConstraint` thành `Conflict`), RowLocks (`LockIdempotencyKeyAsync`, `LockNamedAsync`), CodeGenerator, AuditLogger, repository và cấu hình EF phần chung, quy ước snake_case, DatabaseCollations (`case_insensitive` cho chỉ mục không trùng tên), Migrations/, DatabaseMigrator; Security/: băm mật khẩu; Backup/: `BackupWriter` xuất bảng bằng COPY (dạng file ở `BackupFileFormat`), `BackupImporter` đưa file vào bảng tạm rồi ghi sang bảng thật theo thứ tự phụ thuộc (`.Comparison` quy tắc so, `.Merging` thêm, sửa, xoá), thêm chỗ xoá hẳn dòng thì khai `DeletableTypes` hoặc ghi `purged_rows`, xoá cả khu trọ nhận qua nhật ký nhờ `DeletableOwner`, `GpgFileEncryption` gọi `gpg`; bảng của mỗi phần khai ở `CarWashBackup`, `RentalBackup`, thêm bảng mà quên thì `BackupCoverageTests` đỏ
│  ├─ Modules/Rental/    Rental.Domain/ .Application/ .Infrastructure/ (bảng trong schema `rental`, khai `ToTable(tên, "rental")`) .Api/ (`AddRentalModule`, chính sách `RentalUsers`; `/api/rental/access`, `/properties/{id}` phòng, phí, nhật ký khu, `/admin` PM14 và xoá ảnh CCCD của khách không còn ở phòng, `/properties/{id}/funds`, `/fund-entries` sổ quỹ khu PM12, mã phiếu theo khu `KA-PT00001`; `/properties/{id}/tenants` khách thuê và ảnh CCCD PM06, hợp đồng, nhận cọc và xoá hợp đồng tạo nhầm của phòng PM03, PM07; `/properties/{id}/meter-sheet` bảng chốt chỉ số PM08, `/bills` tạo, xem, cộng trừ, huỷ hoá đơn tháng PM09, PM10, `/leases/{id}/rent-receipts` thu tiền phòng, `/leases/{id}/move-out` trả phòng, xem trước quyết toán, huỷ trả phòng PM11; `/overview` PM01, `/report`, `/admin/report` PM13 và `/report/excel` (`RentalReportQueries` một truy vấn cho từng khu và mọi khu); xoá khu là vào Thùng rác 30 ngày (`/admin/trash`, `TrashCleanupWorker` xoá hẳn khi hết hạn, PF25): thêm bảng của khu thì thêm vào `PropertyRepository.DeleteWithAllDataAsync`, truy vấn khu phải lọc `deleted_at`; mọi mục trong khu xoá qua `/properties/{id}/trash` (`RentalTrashService`, PF26); `BillBalances` nơi duy nhất tính đã thu, còn nợ, `DepositBalances` nơi duy nhất tính cọc đang giữ; `RentalAccess` kiểm tra khu và bảo trì ở từng yêu cầu: khu của người khác là 404). Không tham chiếu CarWash và ngược lại (D2)
│  └─ Modules/CarWash/   CarWash.Domain/ (Common, Catalog: `CategoryTree` giữ quy tắc 2 cấp và trùng tên, `ProductDetails`, `ProductPricing` giá sau giảm; Sales, Cashbook: `FundBalances` số dư theo kỳ; Receivables, Inventory: `StockLedger` nơi duy nhất đổi tồn, giá vốn, `StockDocument`) .Application/ (Common/: `ReportPeriod` khoảng ngày M18 dùng chung; Abstractions/: `ICarWashRowLocks` khoá dòng theo thứ tự ở "Ghi dữ liệu"; interface repository chỉ nạp và thêm, `I...Queries` cho phần đọc như `ICatalogQueries`; use case như `CategoryAdministrationService`, `ProductAdministrationService`, `CategoryTreeLock`; kiểu vào ra dùng chuỗi hằng như `DiscountTypes`, không dùng enum của Domain; dữ liệu ban đầu 9.5; Sales/: `CheckoutHandler`, `OfflineCheckoutHandler` nhận đơn ngoại tuyến (hoá đơn hoặc đơn chờ), `PendingOrderService` ghi, bỏ đơn chờ; Reports/: báo cáo 3 cấp, tổng quan M02, Trash/: `TrashService` Thùng rác F54, bảng ảnh hưởng = làm thử rồi rollback bằng `IUnitOfWork.RunAndRollBackAsync`; Exports/: mô hình file xuất `ExportDocument` dùng chung cho Excel và bản in) .Infrastructure/ (Configurations/: cấu hình EF, ràng buộc 9.3; Repositories/; Queries/; `CarWashRowLocks`) .Api/ (AddCarWashModule, MapCarWashEndpoints; `CarWashAccess.IsManager` nơi duy nhất hỏi vai trò; Catalog/: `/api/car-wash/categories` M10, `/api/car-wash/products` M11 (có bật, tắt theo dõi kho); Sales/: `/api/car-wash/orders` (lưu tạm, thanh toán, danh sách, chi tiết, huỷ), `/sales/catalog`, `/sales/payment-options`; Cashbook/: `/funds` (có `/funds/balances` số dư theo kỳ, `/funds/{id}/opening`), `/fund-entries` giao dịch M12, chi tiết phiếu, phiếu thu, chi, chuyển quỹ tay và huỷ phiếu, `/payment-methods` và `/expense-types` loại chi (F52) chỉ chủ tiệm; Receivables/: `/customers` (danh sách theo trang có nợ, chi tiết có hoá đơn còn nợ và lịch sử thu nợ, `/phone-matches`), `/debt-receipts` thu nợ và huỷ phiếu thu nợ; Inventory/: `/stock-documents` phiếu nhập, kiểm kho, tồn ban đầu, chi tiết và huỷ phiếu nhập, `/stock` tồn kho M23 và lịch sử nhập xuất; Reports/: `/reports` M15–M17 và `/reports/expenses` khoản chi M27, `/overview` M02; Exports/: `/exports` M19 (`format=XLSX` qua ClosedXML ở `ExcelExportWriter`, `format=JSON` cho trang in); Sales/OfflineSyncEndpoints: `/sales/sync-info`, `/orders/offline-checkout`, `/pending-orders` M25; Trash/: `/trash` M28, `TrashCleanupWorker`)
└─ tests/
   ├─ AppManagers.UnitTests/             # Architecture/: chiều tham chiếu, luật phụ thuộc, ranh giới phân hệ (ArchUnitNET); Analyzers/: test AM0001, AM0002; Persistence/: tên bảng, cột theo từ vựng; Common/, Auth/, Records/: quy tắc phần chung (`MoneyExamples` đọc `frontend/src/calculations/moneyExamples.json`); CarWash/: quy tắc của module (CategoryTree, ProductPricing, Product)
   └─ AppManagers.IntegrationTests/      # Http/: test qua HTTP (AppFactory); Database/: PostgreSQL 17 thật qua Testcontainers (migration, ràng buộc, quyền tài khoản app); Persistence/: transaction, khoá, cấp mã, nhật ký (AppServices nối DI như Program.cs); Settings/: init. Cần Docker đang chạy
frontend/                                # React, TypeScript 6 (strict), Vite 8, react-router 8, ESLint, Prettier, Vitest với jsdom
├─ eslint.boundaries.js                  # luật chặn import sai chiều (shared, features, app, car-wash); test ở eslint.boundaries.test.ts
└─ src/  app/ (App: kiểm tra phiên rồi M01 hoặc router theo vai trò; khung `AppLayout` rửa xe và `RentalLayout` phòng trọ, `CarWashShell` giữ đơn đang nhập và chặn đăng xuất cho cả hai, menu mục 3.2, menu tài khoản T20, trang tạm; settings/: khung M20)  calculations/ (nơi duy nhất tính tiền, `BigInt`; `moneyExamples.json` dùng chung với test C#; `firstMonthRent` tiền phòng tháng đầu tính lẻ ngày; `revenueShare` tỷ trọng doanh thu M15, `meterUsage` tiêu thụ điện nước, kể cả thay đồng hồ)  shared/ (api/: httpClient, ApiError, errorMessages, sessionExpiry (401 về M01), queryClient, `sendUntilKnown` tự gửi lại 15 giây khi chưa rõ kết quả; screen-state/: có `queryScreenState` cho TanStack Query, `combineScreenStates`; network/; form/: có `useUnsavedChangesGuard`, `selectAllOnFocus` cho ô số; format/: ngày giờ, tiền, `search` tìm không dấu; PageHeading, `PageHeader` đầu trang (điện thoại thanh trắng có quay lại, máy tính đường dẫn và nút), `morePage` quay lại trang Thêm, `useDropdown` nút mở khung nhỏ, DeleteWithConfirm, useNoticeFromPreviousPage; danh sách theo trang 8.4: `usePagedList` máy tính một trang vừa màn, điện thoại Xem thêm, `PagedListFooter`, `Pagination`, `useRowsThatFitScreen` đo số dòng vừa màn)  features/auth/ (`userRole.ts`: `canManageCarWash`, nơi duy nhất so vai trò; M01, đổi mật khẩu, đăng xuất, mã cài đặt máy, ô mật khẩu mới dùng chung)  features/settings/ (M20: thông tin tiệm, users/, audit-logs/)  features/backup/ (M26 tải bản sao lưu, câu nhắc 7 ngày cho menu; `BackupImportPage` nạp từ file ở `/backup/import`)  features/car-wash/catalog/categories/ (M10; `CategoryFilter` dùng chung với M23: máy tính ô chọn, điện thoại hàng nút)  features/car-wash/catalog/products/ (M11; bật, tắt theo dõi kho ở trang sản phẩm)  features/car-wash/sales/ (domain/: đơn đang nhập, các khoản M06; infrastructure/: lưu đơn đang nhập ở IndexedDB; ui/: M03–M09; `salesPaths.ts`, `newOrderRoutes`, `ordersRoutes`)  features/car-wash/cashbook/ (M12 sổ quỹ, M13 số dư từng quỹ và số dư ban đầu, M14 tạo phiếu, chi tiết và huỷ phiếu; M20 Hình thức thanh toán, Tài khoản, Loại chi)  features/car-wash/customers/ (M21 có nợ, M22 thu nợ, huỷ phiếu thu nợ)  features/car-wash/inventory/ (M23 tồn kho, lịch sử nhập xuất, M24 phiếu kho, chi tiết và huỷ phiếu nhập)  features/car-wash/reports/ (M15–M17, M27)  features/car-wash/overview/ (M02)  features/car-wash/exports/ (M19 bảng xuất, trang in A4 `/reports/print`, tải file)  features/rental/ (phòng trọ; ESLint chặn import chéo với car-wash; `rentalRoutes`, `rentalPaths`, `useRental` khoá truy vấn, `OccurredAtField` ô Thời gian ghi lùi ngày; phần giao diện chung theo `docs/mockups/rental`: `RentalSections`, `StatusTag`, `RentalLogs`, lớp CSS `rental-*`; properties/: `PropertyScope` khu đang mở và quyền ghi, PM02, PM05, PM16 (có `FormerTenantsPage` xoá ảnh CCCD khách cũ, chỉ cấp cao nhất); cashbook/: PM12, tab Quỹ của PM16; leasing/: PM03, PM06, PM07 khách thuê, hợp đồng, nhận cọc, thu nhỏ ảnh CCCD trước khi gửi, PM11 trả phòng (`MoveOutPage`, số tiền lấy từ máy chủ); billing/: PM08 chốt chỉ số (`meterSheet.ts` trạng thái từng phòng), PM09, PM10, `CollectRentSheet` thu tiền dùng chung với PM03, `ShareBill` gửi hoá đơn dạng ảnh (`billImage` vẽ bằng Canvas) hoặc chữ (PF16); reports/: PM01 tổng quan, PM13 báo cáo, xuất Excel; admin/: PM14)  features/car-wash/offline-sync/ (hàng chờ đơn bán khi mất mạng ở IndexedDB, đo lệch giờ `syncClock`, tự gửi `OfflineSyncRunner`, M25, M07 bản ngoại tuyến)  features/car-wash/common/ (quy tắc biển số, số điện thoại; `stockQuantity` hiện số tồn cho M03, M11, M23)  storage/ (IndexedDB `idb`; `deviceCopies` bản sao để mở app và bán khi mất mạng: người đăng nhập, danh mục bán, hình thức thanh toán, đồng hồ đồng bộ)  shared/sheet/ (bảng trượt, `CancelReasonSheet` huỷ phiếu kèm lý do)  shared/period/ (M18 rút gọn)  shared/trash/ (`DeleteButton`, `ImpactSheet`, `TrashList` dùng chung; nút xoá: `DeleteCarWashItem`, `DeleteRentalItem`)  test/showOnDesktop.ts (test bố cục máy tính; mặc định là điện thoại)  test/fakeApi.ts (máy chủ giả cho test; tự trả `/sales/sync-info` ngoài `fetchMock` khi test không khai; `fake-indexeddb` nạp ở `setupFiles`)  public/icon.svg, `vite-plugin-pwa` ở vite.config.ts (service worker lưu vỏ app, không lưu `/api`)
```

Lỗi RS0030, AM0001 hoặc AM0002: đổi sang `long`, `decimal` hoặc `MoneyRounding`. Chỉ tắt lỗi ở đúng dòng, kèm lý do.

Thêm hoặc đổi tham chiếu giữa project: sửa cả `AllowedReferences` trong `ProjectReferenceTests`.

Thêm hoặc đổi gói NuGet: build lại để cập nhật `packages.lock.json` của từng project, commit cùng lúc. Docker restore ở chế độ khoá nên thiếu file khoá là build image hỏng.

Đổi entity hoặc cấu hình EF: tạo migration bằng script, rồi chạy test (`MigrationTests` đỏ nếu quên). Ràng buộc CHECK viết theo tên cột snake_case; so cột có thể trống phải dùng `IS NULL` hoặc `IS NOT DISTINCT FROM`, vì CHECK cho qua khi ra NULL. Hai `HasIndex` cùng cột phải đặt tên riêng, nếu không EF gộp làm một.

### Lệnh (chạy ở thư mục gốc repo)

| Việc | Lệnh |
|---|---|
| Build | `dotnet build AppManagers.slnx` |
| Test toàn bộ | `dotnet test --solution AppManagers.slnx` |
| Test một lớp | `dotnet test --solution AppManagers.slnx --filter-class "*ProjectReferenceTests"` |
| Chạy backend | Lần đầu đặt chuỗi kết nối tới DB thử: `dotnet user-secrets set "ConnectionStrings:App" "Host=127.0.0.1;Port=54321;Database=app_managers_dev;Username=app_managers_app;Password=..." --project backend/src/AppManagers.Host`. Rồi `dotnet run --project backend/src/AppManagers.Host` (http://localhost:5054) |
| Tải bản sao lưu khi chạy backend ngoài Docker | Cần `gpg`. Windows dùng gpg của Git: `dotnet user-secrets set "Backup:GpgPath" "C:\Program Files\Git\usr\bin\gpg.exe" --project backend/src/AppManagers.Host` |
| Cài gói React (lần đầu) | `npm ci --prefix frontend` |
| Chạy React | `npm run dev --prefix frontend` (http://localhost:5173, `/api` chuyển sang backend) |
| Kiểm tra React | `npm run lint --prefix frontend`, `npm run format:check --prefix frontend`, `npm test --prefix frontend`, `npm run build --prefix frontend` |
| Build image | `docker build -t app-managers:dev .` (cần Docker Desktop đang chạy) |
| Chạy bộ thử | Lần đầu chép `.env.example` thành `.env` và đặt giá trị. `docker compose up -d --build`, mở https://localhost:8443. Dừng: `docker compose stop` |
| Lấy chứng chỉ gốc của bộ thử | `docker compose exec caddy cat /data/caddy/pki/authorities/local/root.crt > caddy-root.crt` (cài lên máy hoặc điện thoại để tin HTTPS; không commit) |
| Tạo migration | `./scripts/add-migration.ps1 TenMigration` (tên PascalCase tiếng Anh). Không chạy `dotnet ef migrations add` trực tiếp |
| Chạy migration bộ thử | `docker compose run --rm --build migrate` (bằng tài khoản chủ, rồi cấp quyền cho tài khoản app). Không tự chạy khi mở app |
| Khởi tạo tiệm (một lần, DB mới) | `docker compose run --rm --build app init`: hỏi tên tiệm, chủ tiệm đầu tiên, mật khẩu gõ không hiện; nạp dữ liệu 9.5. DB đã có người dùng thì từ chối |
| Tạo cấp cao nhất (một lần, mục 2.1) | `docker compose run --rm --build app create-super-admin`: hỏi tên đăng nhập, họ tên, mật khẩu gõ không hiện. Đã có thì từ chối (chỉ mục `ux_users_super_admin` chặn cả khi chạy cùng lúc). Mới chạy qua test tích hợp, chưa chạy tay trên bộ thử |
| Đặt lại mật khẩu (admin, mục 16.6) | `docker compose run --rm --build app reset-password`: hỏi tên đăng nhập, mật khẩu mới gõ không hiện; mở khoá tạm, kết thúc mọi phiên của người đó |
| Xoá dữ liệu thử (admin, mục 4.7 bước 5) | Mọi máy đồng bộ hết và đăng xuất, sao lưu, rồi `docker compose run --rm migrate reset-test-data car-wash` (hoặc `rental`: mỗi lần chỉ xoá một module, không ghi tên thì từ chối), xem tên tiệm và số dòng, gõ tên cơ sở dữ liệu. Còn người đăng nhập thì từ chối. Chỉ chạy khi người dùng đồng ý cho đúng lần đó |
| Nạp bản sao lưu vào máy chủ trống (admin, mục 4.11, 16.6) | Sau `migrate`, trước `init` và trước khi tạo người dùng nào: `docker compose run --rm -v "C:\thu-muc:/backup:ro" app import-backup all /backup/ca-hai-2026-12-20.gpg` (hoặc `car-wash`, `rental`), gõ mật khẩu file. Phần đó đã có dữ liệu thì từ chối. Đã thử bằng `docker run`, chưa thử qua compose |
| Dữ liệu mẫu (bộ thử, một lần) | `docker compose cp caddy:/data/caddy/pki/authorities/local/root.crt caddy-root.crt` (không dùng `>` của PowerShell 5.1: ghi UTF-16, Node không đọc được), rồi `$env:NODE_EXTRA_CA_CERTS = "caddy-root.crt"; node scripts/seed-demo-data.mjs`: hỏi tài khoản chủ tiệm, gọi API như app; tạo thu ngân `thungan.mau` / `thungan2026`. Đã có dữ liệu mẫu thì từ chối. Không chạy trên bộ thật |
| Dữ liệu mẫu nhà trọ (bộ thử) | Đặt `NODE_EXTRA_CA_CERTS` như dòng trên, `node scripts/seed-rental-data.mjs`: hỏi tài khoản cấp cao nhất, tạo nhà trọ THA, THB, THC còn thiếu rồi ghi lại số liệu. Xoá thử một nhà trọ rồi chạy lại với `check` để so các nhà trọ khác. Không chạy trên bộ thật |
| Tạo chứng chỉ bộ thật | `./scripts/new-shop-certificate.ps1 -LanIp 192.168.1.10 -RootFolder <USB> -OutputFolder C:\app-managers-prod\certs`; chạy lại để gia hạn hoặc đổi IP |
| Cài, cập nhật bộ thật | Theo `docs/guides/install-shop-pc.md`; lệnh chạy ở thư mục bộ thật, không ở repo |
| Cài, cập nhật trên VPS | Theo `docs/guides/install-vps.md`; build ở máy lập trình rồi chép image sang, không build trên VPS |
| Tạo tài khoản app trên DB thử đã có | Đặt `APP_DB_PASSWORD` trong `.env`, `docker compose up -d db`, rồi `docker compose exec db sh /docker-entrypoint-initdb.d/10-create-app-role.sh` (DB mới thì tự chạy) |

`IntegrationTests` tự tạo container PostgreSQL riêng rồi xoá, không đọc chuỗi kết nối của máy; Docker Desktop phải đang chạy. Container test chỉ mở cổng trên 127.0.0.1 và không dùng Ryuk; test bị dừng giữa chừng thì xoá tay container `postgres:17-trixie` có nhãn `org.testcontainers`.

Test dùng xUnit v3 bản 4 trên Microsoft.Testing.Platform: không dùng `--filter "..."` kiểu VSTest; dùng `--filter-class`, `--filter-method`, `--filter-trait`.

## Đặt tên `[YC]`

- **Tiếng Anh** cho mọi thứ thuộc code: thư mục và file mã nguồn, project, namespace, lớp, hàm, biến, đường dẫn API, trường JSON, giá trị enum, component React, test, tên migration, lệnh, script, cấu hình Docker. Áp dụng cả khi đề xuất thiết kế, vẽ sơ đồ code.
- **Tiếng Việt** cho giải thích, đề xuất, tài liệu, chú thích trong code và chữ trên giao diện.
- **Tiếng Anh** cho nội dung commit (xem phần Git).
- **Tiếng Anh** cho tên file, thư mục tài liệu (nội dung vẫn tiếng Việt). Giữ nguyên mã người dùng thấy (HD, DH, SP...).
- Một khái niệm chỉ dùng một từ tiếng Anh, theo `docs/design/glossary.md`. Từ mới thì thêm vào đó trước.
- Bảng, cột và giá trị enum trong cơ sở dữ liệu: tên theo `docs/design/glossary.md`; ý nghĩa, kiểu và ràng buộc theo mục 9.3.

## Clean code `[YC]`

Ưu tiên code **dễ đọc nhất có thể**. Giữa cách ngắn và cách rõ, chọn cách rõ.

- Tên nói đúng ý định, không viết tắt khó hiểu. Biến có/không đặt dạng `isPaid`, `canOweDebt`.
- Mỗi hàm, lớp, component làm một việc. Hàm dài hoặc khó đặt tên thì tách theo ý nghĩa, không tách chỉ để ngắn.
- Dùng return sớm, tránh `if` lồng nhau và biểu thức ba ngôi lồng nhau.
- Không để số, chuỗi đặc biệt rải rác: dùng hằng số hoặc enum có tên.
- Không dùng tham số `bool` để đổi cách chạy của hàm; tách thành hai hàm có tên rõ.
- Chú thích nói **vì sao** và dẫn mục tài liệu (ví dụ `// mục 4.3, bước 5`), không kể lại code.
- Không lặp lại quy tắc nghiệp vụ. Với code chỉ giống nhau tình cờ, chưa vội gộp.
- Chọn cách đơn giản nhất đáp ứng tài liệu: không thêm lớp, interface, tham số cho nhu cầu chưa có. Không để code chết hay code bị chú thích lại.
- Không nuốt lỗi: không có `catch` rỗng. TypeScript bật `strict`, không dùng `any`.
- Test đặt tên theo hành vi, đọc được theo thứ tự chuẩn bị, thực hiện, kiểm tra.
- Quy tắc nào máy kiểm tra được thì đưa vào analyzer, ESLint hoặc test; không tắt cảnh báo nếu không ghi lý do.

## Quy tắc không được sai

Chi tiết ở mục 4.3, 4.10, 6 và 16.2. Đọc các mục này trước khi sửa code liên quan.

**Tiền và số**
- Tiền: `long`/`bigint`, đơn vị đồng. Số lượng, phần trăm: `decimal`/`numeric`. Không dùng `double`, `float`.
- Làm tròn qua một hàm chung với `MidpointRounding.AwayFromZero`.
- Máy chủ luôn tính lại tiền. React chỉ tính để xem trước, bằng số nguyên phần nghìn và `BigInt`.
- Doanh thu khác tổng thu quỹ; thu nợ không phải doanh thu.

**Ghi dữ liệu**
- Hoá đơn, phiếu thu, số nợ và trừ kho ghi trong **một transaction**.
- Khoá theo 8 bậc, không đi ngược, khoá trước rồi mới nạp: mã chống trùng → đơn chờ (`PendingOrder`) → đơn theo id → phiếu (thu nợ, kho, quỹ) theo id → khách → sản phẩm theo id → người dùng theo id → bộ đếm mã (cấp một lần). Đơn dùng `FOR UPDATE`; phiếu, khách, sản phẩm, người dùng dùng `FOR NO KEY UPDATE`. Thanh toán kiểm tra đúng thứ tự 7 bước ở mục 4.3.
- Đơn và lần thanh toán có mã chống trùng riêng; thu nợ, phiếu kho, phiếu quỹ cũng có mã. Gửi lại không được ghi hai lần.
- Mã HD, DH, phiếu lấy từ bảng `counters` (`bo_dem` ở 9.3) trong cùng transaction, không dùng `SEQUENCE`.
- Không tự xoá dòng đã ghi: huỷ, hoặc vào Thùng rác qua `TrashService`, `RentalTrashService`, `UserTrashService` (mục 4.12). Mỗi lần xoá là một dòng `trash_entries`, dòng bị xoá trỏ về bằng `trash_entry_id`; đủ 30 ngày thì xoá hẳn và ghi `purged_rows`. Bảng khai `IsHiddenInTrash` (đơn, phiếu, khách, phòng, hợp đồng, hoá đơn...) tự bỏ dòng đã xoá; bảng khai `IsTrashable` (hàng hoá, danh mục, quỹ, hình thức, loại chi) phải gọi `.NotInTrash()`; SQL viết tay phải tự lọc, chống gửi lại phải `IgnoreQueryFilters`. Thêm bảng trỏ tới mục xoá được thì sửa `MarkAsync` và `PurgeAsync` của `TrashRepository`, `RentalTrashRepository`.
- Đổi cấu trúc bằng migration, không sửa migration đã chạy trên dữ liệu thật.

**Thời gian**
- Lưu `timestamptz` theo UTC, chia ngày theo `Asia/Ho_Chi_Minh`. Dùng giờ máy chủ, trừ giờ bán của đơn ngoại tuyến (mục 4.10).

**Quyền và dữ liệu riêng**
- Mọi API kiểm tra quyền ở máy chủ theo bảng 2.2; ẩn nút là chưa đủ.
- Thu ngân nhận kiểu trả về riêng, không có giá vốn, lợi nhuận, số dư quỹ.
- Điện thoại không lưu giá vốn, báo cáo, quỹ. Không ghi mật khẩu, cookie, thông tin khách vào log.

**Ngoại tuyến**
- Không làm mất đơn chờ đồng bộ khi cập nhật app; máy chủ phải nhận được đơn từ bản app liền trước.
- React gọi API bằng đường dẫn tương đối `/api/...`, không ghi cứng IP hay tên miền.

**Giao diện**
- Theo mục 7, 8: vùng bấm từ 48 × 48 px, không vỡ ở 360 px và chữ 130%, mỗi màn một nút chính.
- Đủ trạng thái: tải, trống, lỗi, mất mạng, không có quyền, đang gửi.

## Dữ liệu thật

Máy lập trình có thể cũng là máy chủ đang bán hàng (mục 16.3).

- Chỉ chạy test, migration và dữ liệu mẫu với cơ sở dữ liệu thử. Không chắc là bản thử thì dừng và hỏi.
- Không chạy `docker compose down -v`, `docker volume rm/prune`, `dotnet ef database drop` hay lệnh xoá dữ liệu khác khi chưa được người dùng đồng ý cho đúng lần đó.

## Cách làm và điều kiện xong

- Chia việc nhỏ, mỗi bước app vẫn chạy được. Việc lớn hoặc đổi kiến trúc: trình bày kế hoạch trước.
- Không sửa phần không liên quan.
- Công thức tiền và kho: viết test từ ví dụ 6.2–6.6. Ví dụ 6.2 dùng chung cho C# và React. Sửa lỗi: viết test tái hiện lỗi trước.
- Test transaction và khoá dòng với PostgreSQL thật, không dùng cơ sở dữ liệu giả trong bộ nhớ.
- Không sửa kết quả mong đợi để test qua; kết quả đúng lấy từ tài liệu.

Xong khi: build và test liên quan đều qua, nghiệm thu liên quan đạt, code khớp tài liệu (chỗ khác nhau đã báo và ghi vào `PROGRESS.md`), `docs/ghi-chep/PROGRESS.md` đã cập nhật theo phần "Cách ghi", và đã commit theo phần Git. Báo rõ phần nào chưa chạy hoặc chưa kiểm tra.

Không sửa `docs/design/` khi người dùng chưa đồng ý. Cần đổi quy tắc nghiệp vụ thì hỏi trước; được đồng ý thì sửa tài liệu, thêm dòng vào `docs/design/decision-log.md`, rồi mới sửa code.

## Subagent

Agent review và kiểm tra bảo mật chỉ gọi khi **hoàn tất một giai đoạn lớn** (mục 13.1, xem phần Git). Các bước và tính năng trong giai đoạn không gọi. Trước khi bắt đầu một giai đoạn có thể hỏi `system-architect`.

Kiểm tra lại nhận xét của agent với code và tài liệu trước khi sửa. Hỏi kiến trúc qua `system-architect`, không dùng thẳng skill `architecture-advisor` (mặc định của skill này trái tài liệu).

## Git

- **Commit ngay khi xong mỗi việc**, không chờ người dùng yêu cầu: một chức năng, một lần sửa lỗi, một lần sửa tài liệu hay cấu hình. Mục đích là lịch sử Git ghi riêng từng việc.
- Chỉ commit khi việc đã đạt "Xong khi" (build, test liên quan qua). Chưa đạt thì không commit, báo người dùng phần còn lỗi.
- Các bước, tính năng trong một giai đoạn: commit bình thường, không gọi agent review hay kiểm tra bảo mật.
- **Review khi hoàn tất một giai đoạn lớn** (mục 13.1), trước khi chuyển giai đoạn sau:
  1. Gọi song song agent `code-reviewer` (clean code, đối chiếu phần "Clean code") và `security-auditor` (bảo mật, đối chiếu "Quyền và dữ liệu riêng" và "Biến môi trường và bí mật"). Đưa cho agent toàn bộ thay đổi của giai đoạn (`git diff <commit trước khi bắt đầu giai đoạn>`).
  2. Gọi thêm theo phần thay đổi: `business-rules-reviewer` nếu đụng tiền, kho, đơn; `database-reviewer` nếu có bảng, migration, truy vấn; `ui-reviewer` nếu có màn hình.
  3. Kiểm tra từng nhận xét với code và tài liệu thiết kế (tài liệu ưu tiên hơn agent). Sửa lỗi thật, build và test lại, rồi commit phần sửa.
  4. Báo người dùng ngắn gọn: đã review gì, sửa gì, nhận xét nào bỏ qua và vì sao.
- Mỗi commit một việc, không gộp nhiều việc. Nội dung bằng tiếng Anh, có mã F hoặc NT nếu có. Dòng đầu nói việc gì, các dòng sau nói vì sao.
- Dòng đầu bắt đầu bằng một gitmoji rồi dấu cách, ví dụ `✨ Add order payment (F-07)`. Chọn theo loại việc: ✨ tính năng, 🐛 sửa lỗi, ✅ test, ♻️ sửa cấu trúc code, 📝 tài liệu, 🔧 cấu hình, 🔒️ bảo mật, 🗃️ migration, 💄 giao diện, ⬆️ nâng gói, 🏗️ kiến trúc. Dùng ký tự emoji, không dùng mã `:sparkles:`.
- Push chỉ khi người dùng yêu cầu.
- **Không ghi thông tin về Claude trong commit**: không thêm `Co-Authored-By: Claude...`, không thêm "Generated with Claude Code", không nhắc Claude hay AI trong nội dung commit, tên nhánh, tag, pull request. Tác giả là tài khoản Git của người dùng. Quy định này ưu tiên hơn hướng dẫn mặc định của công cụ.

## Biến môi trường và bí mật

- Không commit biến môi trường hay bí mật: mật khẩu cơ sở dữ liệu, chuỗi kết nối có mật khẩu, khoá API, token, khoá chứng chỉ, khoá giải mã bản sao lưu, bản sao lưu có dữ liệu thật.
- Giá trị thật chỉ để trong `.env` (Docker Compose, Vite) hoặc `dotnet user-secrets` (chạy backend lúc lập trình). Không ghi vào mã nguồn, `appsettings*.json`, `docker-compose*.yml`, `Dockerfile`, test hay tài liệu.
- Commit `.env.example` chỉ có tên biến và giá trị giả. Thêm, đổi tên hoặc xoá biến thì sửa file này cùng lúc.
- Biến `VITE_*` nằm trong file JavaScript gửi xuống trình duyệt, ai cũng đọc được. Không đặt bí mật vào đó.
- Trước khi commit: xem `git status` và `git diff --cached`. Không dùng `git add -f` với file bị `.gitignore` chặn. Thêm loại file bí mật mới thì bổ sung `.gitignore` trước.
- Lỡ commit bí mật: dừng, báo người dùng và đổi bí mật đó ngay. Chỉ xoá file ở commit sau là chưa đủ vì lịch sử Git vẫn giữ.
