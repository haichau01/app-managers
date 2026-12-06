# Thiết kế source base

04/12/2026 · Trạng thái: **đã chốt**, chưa tạo project. Thay cho [đề xuất cấu trúc](2026-12-03-de-xuat-cau-truc-solution.md) (giữ lại làm lịch sử). Theo tài liệu thiết kế 1.9.

Nguồn: đề xuất của `system-architect`, hai lần rà soát ([03/12](2026-12-03-ra-soat-source-base.md), [04/12](2026-12-04-ra-soat-thiet-ke-app-managers.md)) và lần rà soát cuối ngày 04/12/2026. Các quyết định người dùng đã chốt ở mục 13.

**T3, T14 đã trả lời** (04/12/2026), ghi vào mục 9.3, tài liệu phiên bản 1.10.

## 1. Cấu trúc

Clean Architecture. Một ứng dụng, một cơ sở dữ liệu, một `AppDbContext`. Solution `AppManagers`; `CarWash` là module trọn gói có bộ project riêng.

Cách gọi: **module** là một mảng quản lý có bộ project riêng (`CarWash`). **Phân hệ** là thư mục bên trong (`Sales`, `Cashbook`...).

```text
app-managers/
├─ AppManagers.slnx  global.json  .editorconfig  .gitattributes
├─ .gitignore  .dockerignore  .env.example
├─ Dockerfile  compose.yml  compose.prod.yml
├─ backend/
│  ├─ Directory.Build.props  Directory.Packages.props  BannedSymbols.txt
│  ├─ src/
│  │  ├─ AppManagers.Host/               # app chạy chính: Program.cs, cookie auth, CurrentUser, ProblemDetails, JSON
│  │  │  ├─ Auth/ Settings/              # endpoint của phần chung
│  │  │  └─ Commands/                    # migrate, init, reset-password
│  │  ├─ AppManagers.Shared/             # phần chung, không có EF Core, ASP.NET
│  │  │  ├─ Common/                      # MoneyRounding, VietnamClock, DiacriticsRemover, BusinessRuleException
│  │  │  ├─ Abstractions/                # IUnitOfWork, IRowLocks, ICurrentUser, ICodeGenerator, IAuditLogger, IInitialDataSeeder
│  │  │  ├─ Records/                     # Counter, AuditLog; Domain của module không dùng
│  │  │  └─ Auth/ Settings/              # mỗi phân hệ có Domain/ và Application/
│  │  ├─ AppManagers.Infrastructure/     # hiện thực phần chung
│  │  │  ├─ Persistence/                 # AppDbContext, UnitOfWork, RowLocks, Migrations; EF của Records, Auth, Settings
│  │  │  ├─ Security/                    # mã hoá mật khẩu
│  │  │  └─ Integrations/                # dịch vụ ngoài, khi cần (mục 3)
│  │  └─ Modules/
│  │     └─ CarWash/
│  │        ├─ CarWash.Domain/           # entity, công thức, quy tắc
│  │        │  ├─ Common/                # BusinessLine (chỉ CAR_WASH), IdempotencyCheck (giai đoạn 3)
│  │        │  └─ Catalog/ Sales/ Cashbook/ Receivables/ Inventory/
│  │        ├─ CarWash.Application/      # use case và interface mà use case cần
│  │        │  ├─ Abstractions/          # ICarWashRowLocks
│  │        │  └─ Catalog/ Sales/ ...  Reports/
│  │        ├─ CarWash.Infrastructure/   # Configurations, Repositories, Queries, CarWashRowLocks
│  │        └─ CarWash.Api/              # endpoint /api/car-wash/...
│  └─ tests/
│     ├─ AppManagers.UnitTests/          # Domain, hàm thuần; Architecture/ kiểm tra chiều phụ thuộc
│     └─ AppManagers.IntegrationTests/   # handler, HTTP với PostgreSQL thật
├─ frontend/                             # mục 8
├─ shared-test-cases/                    # JSON ví dụ 6.2, C# và React cùng đọc
└─ deploy/                               # Caddyfile, script cập nhật, sao lưu
```

**Chiều phụ thuộc** (mũi tên là "tham chiếu tới"):

```mermaid
flowchart TD
  Host[AppManagers.Host] --> Api[CarWash.Api]
  Host -.chỉ Program.cs và lệnh migrate.-> Infrastructure[CarWash.Infrastructure]
  Host -.chỉ Program.cs và lệnh migrate.-> SharedInfrastructure[AppManagers.Infrastructure]
  Host -.chỉ chép DLL, không dùng kiểu.-> Application
  Host -.chỉ chép DLL, không dùng kiểu.-> Domain
  Host --> Shared[AppManagers.Shared]
  Api --> Application[CarWash.Application]
  Api --> Shared
  Infrastructure --> Application
  Infrastructure --> Domain[CarWash.Domain]
  Infrastructure --> SharedInfrastructure
  Infrastructure --> Shared
  Application --> Domain
  Application --> Shared
  Domain -.chỉ Common.-> Shared
  SharedInfrastructure --> Shared
```

- `Shared` và `AppManagers.Infrastructure` **không tham chiếu module nào**. Cần module làm gì thì khai interface ở `Shared.Abstractions`, module hiện thực.
- Đặt `DisableTransitiveProjectReferences` trong `Directory.Build.props`, khai đủ tham chiếu trực tiếp như sơ đồ. Giới hạn không kiểm tra được lúc build thì dùng test kiến trúc: `Host` chỉ chạm `Infrastructure` ở `Program.cs` và `migrate`; `Host` không dùng kiểu của `Application`, `Domain`; `CarWash.Domain` chỉ dùng `Shared.Common`.
- `Host` tham chiếu **mọi** project chạy được, kể cả `Application`, `Domain`: tham chiếu bắc cầu đã tắt nên project nào `Host` không khai thì DLL không có trong bản build, app lỗi lúc chạy. Test kiểm tra `Host` khai đủ. Project test chạy cả app thì bật lại tham chiếu bắc cầu. *(Sửa 04/12/2026, người dùng chọn, sau khi bước 2 phát hiện bản publish thiếu DLL.)*
- `CarWash.Api` không tham chiếu `Domain`. Kiểu ra của `Application` không chứa kiểu của `Domain`; trạng thái và loại dùng **chuỗi hằng theo từ vựng** (`"DRAFT"`). Thử ở bước 1.
- `AppManagers.Infrastructure` là project riêng vì đặt EF Core trong `Shared` thì `CarWash.Domain` cũng phụ thuộc EF Core.
- **Một `AppDbContext`** để giữ một transaction. Module đăng ký assembly chứa cấu hình EF của mình; repository dùng `dbContext.Set<Order>()`. Migration lưu ở `AppManagers.Infrastructure`, **luôn tạo với project khởi động là `Host`** qua một script cố định (mục 10).
- `IRowLocks` (Shared) khoá mã chống trùng và người dùng. `ICarWashRowLocks` (CarWash) khoá đơn chờ, đơn, phiếu, khách, sản phẩm. **Hai interface độc lập**, use case tiêm cả hai; thứ tự khoá theo mục 5.
- `init`: một use case ở `Shared` mở transaction rồi gọi lần lượt các `IInitialDataSeeder`. CarWash nạp thư mục, sản phẩm, quỹ, hình thức thanh toán (mục 9.5).
- Test kiến trúc kiểm tra `Auth/Domain`, `Settings/Domain` không dùng `Application` hay `Abstractions`.

Bảng dưới áp dụng cho bộ project của module. Phần chung theo cùng quy tắc: `Shared` như `Domain` và `Application`, `AppManagers.Infrastructure` như `Infrastructure`, `Host` như `Api`.

| Lớp | Chứa | Không được có |
|---|---|---|
| `Domain` | Entity, trạng thái, công thức tiền và giá vốn, `CheckoutPolicy`, `InvoiceCalculator` | Gói ngoài, EF Core, ASP.NET, giờ hệ thống |
| `Application` | Use case, thứ tự khoá, quyền theo dữ liệu, kiểu vào và ra, interface | EF Core, Npgsql, `HttpContext` |
| `Infrastructure` | EF Core, SQL khoá dòng; riêng phần chung thêm migration, mã hoá mật khẩu, dịch vụ ngoài | Quy tắc nghiệp vụ |
| `Api` | Định tuyến, quyền theo vai trò, kiểm tra hình thức; riêng `Host` thêm cookie, JSON, đổi lỗi thành ProblemDetails | Công thức, `AppDbContext` trong endpoint |

**Quy ước:**

- **Use case** là lớp thường, tiêm thẳng vào endpoint, không dùng MediatR. Luồng phức tạp mỗi lớp một việc (`CheckoutHandler`). CRUD đơn giản gom một lớp cho mỗi aggregate (`CategoryService`).
- **Đọc:** mỗi phân hệ một interface truy vấn (`ISalesQueries`), trả thẳng kiểu kết quả. Endpoint gọi thẳng interface này khi quyền chỉ theo vai trò; có quyền theo dữ liệu (thu ngân chỉ xem hôm nay) thì phải qua use case.
- **Repository** theo từng aggregate, chỉ nạp và thêm, không khoá, không tự lưu. Không có `IRepository<T>` chung, không trả `IQueryable`. *Ngoại lệ phần chung (người dùng chốt 06/12/2026, R1):* `Auth` chỉ khoá một bảng nên repository của `Auth` được tự khoá dòng (`UserRepository`), ghi thẳng (`UserSessionRepository.ExecuteUpdateAsync`) và trả kiểu đọc (`UserRepository.ListAsync`). CarWash giữ đúng quy tắc trên: khoá qua `ICarWashRowLocks`, đọc qua `I...Queries`.
- **Entity dùng chung cho nghiệp vụ và EF**, `private set`, đổi trạng thái qua phương thức. Entity khác phân hệ nối bằng id, không có navigation.
- **Id** là `bigint identity`, khớp `nhat_ky.doi_tuong_id bigint` (9.3).
- **Không trả entity ra API.** Kiểu ra của `Application` dùng luôn cho JSON; chỉ chép sang DTO khác khi phải giữ tương thích bản app cũ. Thu ngân có kiểu riêng, không có giá vốn.
- **Interface** chỉ tạo khi phần hiện thực cần thứ `Application` không được tham chiếu. `ICurrentUser` hiện thực ở `Host`; khi chạy lệnh dòng lệnh thì nhật ký ghi nguồn `ADMIN`, không có người dùng (T3).
- **Lỗi nghiệp vụ:** `BusinessRuleException` có `Code`, `Kind` (`Invalid`, `Forbidden`, `NotFound`, `Conflict`) và **dữ liệu kèm** (từ điển, không chứa thông tin khách), ví dụ mã phiếu đã ghi (N31), giờ thu và id hoá đơn (4.3 bước 3). Không chứa mã HTTP. Ném lỗi nghĩa là **không lưu gì**.
- **Từ chối nhưng vẫn phải lưu** thì trả kết quả và commit: đăng nhập sai (tăng số lần sai, ghi nhật ký), đơn ngoại tuyến vào Chờ xử lý.
- **Xoá sản phẩm:** máy khác vừa thêm vào đơn thì khoá ngoại chặn; đổi đúng lỗi này thành `Conflict`, không để 500.
- **Kiểm tra dữ liệu:** hình thức (trống, độ dài) ở `Api`; quy tắc ở `Domain`; không trùng có thêm ràng buộc PostgreSQL.
- **Giờ** lấy qua `TimeProvider` ở `Application` rồi truyền vào `Domain`.
- **Tiền và số:** cột tiền là `long`, số lượng và phần trăm là `decimal`, giá vốn đơn vị `decimal(15,4)`. Không dùng kiểu bọc; máy kiểm tra bằng analyzer (mục 4).

Không tạo trước thư mục use case của giai đoạn sau. Entity tạo đủ ngay giai đoạn 1 vì phải có đủ bảng (mục 13.1), nhưng chỉ có thuộc tính và cấu hình EF; phương thức viết khi làm use case.

Bổ sung `.gitignore` trước khi tạo project: `backend/src/AppManagers.Host/wwwroot/`, `**/playwright/.auth/`, `*.sql.gz`, `compose.override.yaml`, `docker-compose.override.yaml`. `.dockerignore` chặn `.env*`, `secrets`, `backups`, `.git`, `node_modules`, `bin`, `obj`.

## 2. Module và phân hệ

**Chiều giữa các phân hệ**, áp dụng cho `Domain` và `Application`. `Auth` thuộc phần chung, còn lại thuộc `CarWash`:

```mermaid
flowchart TD
  Sales --> Receivables
  Sales --> Inventory
  Sales --> Cashbook
  Sales --> Catalog
  Sales -.chỉ đọc người bán.-> Auth
  Receivables --> Cashbook
  Inventory --> Catalog
  Inventory --> Cashbook
```

- Không có phân hệ `OfflineSync` ở backend. Nhận đơn ngoại tuyến và xử lý đơn vướng thuộc `Sales`, vì thanh toán phải đọc đơn chờ (bước 1 mục 4.3).
- `Reports` chỉ có truy vấn đọc. `CarWash.Infrastructure` được chạm nhiều phân hệ, cả bảng của phần chung, cho khoá ngoại và truy vấn báo cáo.
- `Catalog` cần biết "đã từng bán", `Receivables` cần số nợ từng đơn: mỗi phân hệ khai interface truy vấn của mình, SQL ở `Infrastructure`, không gọi `Sales`.
- Mọi phân hệ được dùng `Common`; `Abstractions` chỉ dùng ở `Application`. Test liệt kê đúng các cạnh cho phép, không ngầm cho phép bắc cầu.
- Bảng nào thuộc phân hệ nào: xem [từ vựng](../.claude/glossary.md). Chỉ phân hệ sở hữu được ghi.
- **Bên phải ghi trong cùng transaction là bên được gọi.** Không dùng sự kiện cho tiền, nợ, quỹ, kho.

**Tồn kho và giá vốn:** một entity `Product` trong `Catalog`:

| Phương thức | Quy tắc |
|---|---|
| `SetManualCostPrice` | Từ chối khi đang theo dõi kho |
| `EnableStockTracking(now)`, `DisableStockTracking()` | Chỉ tắt khi tồn bằng 0 |
| `ApplyStockChange(...)` | Chỉ `Inventory.StockLedger` gọi, luôn kèm một `StockMovement`; test kiến trúc chặn nơi khác |

Sửa sản phẩm ở M11 cũng khoá dòng sản phẩm, để không chạy đua với lần bán. Một test tích hợp kiểm tra tồn bằng tổng biến động.

**Thêm phân hệ vào CarWash**, đi từ trong ra ngoài:

1. Xác định yêu cầu, bảng và quyền với người dùng; thêm vào từ vựng và danh sách cạnh cho phép.
2. `CarWash.Domain`: entity, quy tắc; kèm unit test.
3. `CarWash.Application`: use case, interface.
4. `CarWash.Infrastructure`: cấu hình EF, repository; tạo migration ở `AppManagers.Infrastructure`.
5. `CarWash.Api`: file `...Endpoints.cs`, khai báo quyền.
6. `frontend/src/features/car-wash/`.

**Thêm module mới** (như `Cafe`): tách phần dùng chung trước (mục 3), tạo `Modules/Cafe/` với 4 project tương tự, rồi thêm `AddCafeModule()` và `MapCafeEndpoints()` vào `Program.cs`. CarWash đăng ký bằng `AddCarWashModule()` và `MapCarWashEndpoints()`. Các module không tham chiếu thẳng nhau. **Không chép `Sales`, `Cashbook`, `Inventory` thành bản thứ hai.**

## 3. Mở rộng sau

Chỉ chuẩn bị cấu trúc, chưa làm ở bản đầu (mục 9.4: không làm thêm gì khác cho mảng khác).

| Mảng | `BusinessLine` | Dùng lại | Phần mới, tên dự kiến |
|---|---|---|---|
| Cà phê | `CAFE` | Catalog, Sales, Cashbook, Inventory, Reports | `Cafe`: bàn, pha chế. `Recipes`: định mức nguyên liệu |
| Kho, bán vật tư | `SUPPLIES` | Như trên, thêm Receivables | `Suppliers`: nhà cung cấp, nợ phải trả. Nhiều kho: mở rộng `Inventory` |
| Đồ gia dụng | `HOME_APPLIANCES` | Như trên, thêm Receivables | `Warranty`: số sê-ri, bảo hành |

Khi làm mảng thứ hai, tách phần ở cột "Dùng lại" ra khỏi `CarWash` trước. Bảng dữ liệu giữ nguyên, chỉ chuyển code; đường dẫn `/api/car-wash/...` giữ cho bản app cũ. Phần mới chỉ là dự đoán, chốt khi có yêu cầu thật.

**Giữ từ bản đầu:**

1. Cột `business_line` ở thư mục, khách, đơn, quỹ, mặc định `CAR_WASH`, máy chủ tự gán. Giá trị chỉ khai một chỗ ở `CarWash.Domain/Common`; `Shared` không biết mảng nào. **Chưa có bộ lọc tự động** (người dùng chốt 04/12/2026); `HasQueryFilter` và test chống lẫn mảng thêm khi làm mảng thứ hai.
2. Chỉ `Inventory` ghi tồn và giá vốn của hàng đang theo dõi kho (mục 2).
3. Thông tin riêng của mảng để ở bảng riêng trỏ tới đơn hoặc dòng đơn, không thêm cột vào bảng đơn.
4. React tách theo `features/`, tải từng phần khi mở.

**Dịch vụ ngoài** (mail, hoá đơn điện tử), chưa làm ở bản đầu:

- Interface ở `AppManagers.Shared/Abstractions`; lớp gọi nhà cung cấp ở `AppManagers.Infrastructure/Integrations`.
- **Không gọi dịch vụ ngoài trong transaction.** Use case ghi việc cần gửi vào bảng `background_jobs` cùng transaction; `BackgroundService` gửi sau, thử lại giãn dần, có giới hạn. Không cần message broker.
- Có thể gửi trùng nếu app tắt giữa chừng: dịch vụ không được trùng phải có mã chống trùng. Bảng việc chỉ lưu id, không chép thông tin khách.
- Dịch vụ gọi ngược về app cần thiết kế riêng vì máy tại tiệm không mở ra Internet (16.3).

## 4. Mẫu thiết kế

Chỉ dùng mẫu giải quyết một nhu cầu có thật trong tài liệu. Mỗi mẫu có **một tên và một chỗ đặt cố định**. Cột "Khi nào" cho biết giai đoạn bắt đầu dùng; không tạo trước.

**Backend**

| Mẫu | Ở đâu | Để làm gì | Khi nào |
|---|---|---|---|
| Unit of Work | `IUnitOfWork` (mục 5) | Hoá đơn, phiếu thu, nợ, kho trong một transaction | GĐ 1 |
| Repository theo aggregate | `CarWash.Infrastructure/Repositories` | Chỉ nạp và thêm; không khoá, không lưu | GĐ 1 |
| Domain model giàu hành vi | Entity ở `Domain` | `private set`, đổi trạng thái qua phương thức | GĐ 1 |
| Factory method | Hàm tĩnh trên entity | Không tạo được entity thiếu dữ liệu bắt buộc | GĐ 1 |
| Policy trả quyết định | `CheckoutPolicy` | Trả `Proceed`, `Replay`, `Reject` thay cho `if` rải rác | GĐ 2 |
| Hàm thuần tính toán | `MoneyRounding`, `InvoiceCalculator` | Test bằng ví dụ 6.2–6.6, không cần cơ sở dữ liệu | GĐ 1 (làm tròn), GĐ 2 |
| Tách đọc và ghi, một cơ sở dữ liệu | `I...Queries` | `Select` thẳng ra kiểu kết quả, `AsNoTracking`, không nạp entity | GĐ 1 |
| Ports and adapters | `Abstractions` ↔ `Infrastructure` | Thay giờ (`TimeProvider`) bằng bản giả khi test. **Cơ sở dữ liệu luôn là PostgreSQL thật** | GĐ 1 |
| Composition root | `Program.cs` (`AddCarWashModule()`) | Nối phần thật ở một chỗ | GĐ 1 |
| Khoá bi quan theo thứ tự | `IRowLocks`, `ICarWashRowLocks` | Tránh deadlock; nhiều id khoá trong một câu lệnh, `ORDER BY id` | GĐ 1 |
| Khoá chống trùng | `pg_advisory_xact_lock(kind, hash)` | Gửi lại không ghi hai lần | GĐ 1 |
| Một cửa ghi tồn | `Inventory.StockLedger` | Tồn luôn bằng tổng biến động | GĐ 3 |
| Kiểm tra gửi lại phiếu | `IdempotencyCheck` | Một luật N31 cho thu nợ, phiếu kho, phiếu quỹ | GĐ 3 |
| Đổi lỗi ở một chỗ | `BusinessRuleException.Kind` → ProblemDetails | Use case không biết mã HTTP | GĐ 1 |
| Options | `IOptions<T>` + `ValidateOnStart` | Cấu hình sai thì app không khởi động | GĐ 1 |
| Nhóm endpoint | `MapGroup` mỗi phân hệ, policy ở nhóm | Không quên quyền ở từng endpoint | GĐ 1 |
| Test Data Builder | `OrderBuilder`... ở project test | Test chỉ ghi phần mình quan tâm | GĐ 2 |
| Transactional outbox | `background_jobs` | Chỉ cho dịch vụ ngoài, **không** dùng cho tiền, nợ, quỹ, kho | Khi cần |

Chi tiết:

1. **Tiền và số: analyzer, không kiểu bọc** (người dùng chốt 04/12/2026). `BannedSymbols.txt` cấm `System.Double`, `System.Single`, `Math.Round`, `decimal.Round`. Chỉ `MoneyRounding` được làm tròn, tắt cảnh báo ở đúng file đó và ghi lý do. Kèm test từ 6.2–6.6. Thử ở bước 1 xem cấm theo kiểu có báo lỗi ở phần khai báo không.
2. **Giao dịch quỹ: factory theo loại, không có `FundLedger`** (người dùng chốt 04/12/2026). `FundEntry.ForSale`, `ForDebtCollection`, `ForRefund`, `ForStockPurchase`, `ForManual`, `ForTransfer`. Mỗi hàm nhận **mã phiếu đã cấp sẵn** (mọi mã cấp một lần, mục 5 bậc 8) và đòi đủ khoá ngoại bắt buộc theo loại (9.3). PostgreSQL có ràng buộc `CHECK` theo từng loại. Huỷ phiếu nhập kéo theo huỷ phiếu chi (6.6 quy tắc 7) nằm trong use case huỷ.
3. **Trạng thái:** chỉ `Order` có bảng chuyển trạng thái: [mới] → `DRAFT` hoặc `COMPLETED`; `DRAFT` → `COMPLETED` hoặc `CANCELLED`; `COMPLETED` → `CANCELLED` (4.1, 9.3). Một test duyệt mọi cặp. `PendingOrder` (`WAITING` → `RECORDED`, `DISCARDED`) và phiếu (`ACTIVE` → `CANCELLED`) chỉ cần một lệnh kiểm tra.
   - **Use case** quyết định trả lời người dùng: `CheckoutPolicy` (4.3 bước 1–6), "phiếu đã huỷ thì trả trạng thái hiện tại" (N33).
   - **Phương thức entity** chỉ chặn lỗi lập trình bằng `InvalidOperationException` (thành 500), không ném lỗi nghiệp vụ, để một quy tắc không nằm hai nơi.
4. **`IdempotencyCheck`** ở `CarWash.Domain/Common`. Bản dữ liệu để so chỉ tạo **từ một record đầu vào của Domain**, dùng cho cả lệnh gửi lên lẫn phiếu đã lưu, để hai bên không lệch. Trả `New`, `Replay` hoặc `Conflict` kèm mã phiếu. Lưu tạm và thanh toán không dùng vì luật khác (mục 5). Mỗi loại phiếu có test: giống hệt thì trả kết quả cũ, khác một trường thì bị từ chối.
5. **Options** chỉ cho cấu hình triển khai: chuỗi kết nối, địa chỉ Caddy được tin. Quy tắc nghiệp vụ như phiên 30 ngày, sai 5 lần khoá 15 phút là **hằng số có tên**, không đưa vào cấu hình.
6. **Kiểm tra hình thức:** dùng `AddValidation()` của Minimal API .NET 10. Thử ở bước 1: kiểu request ở project khác có được kiểm tra không (có thể cần `[ValidatableType]`, đang thử nghiệm); lỗi trả về phải có trường `code` (chỉnh qua `IProblemDetailsService`). Không được thì kiểm tra bằng tay ở endpoint, vẫn không thêm FluentValidation.

**React**

| Mẫu | Ở đâu | Để làm gì | Khi nào |
|---|---|---|---|
| Ports and adapters | `application` khai kiểu, `app/composition.ts` lắp | Thay IndexedDB, giờ, gửi đơn bằng bản giả khi test | GĐ 2 |
| Union trạng thái màn hình | `ScreenState`, `ScreenStateView` | Tải, trống, lỗi, mất mạng, không có quyền, có dữ liệu; `switch` có kiểm tra `never` nên thiếu trạng thái là lỗi biên dịch. "Đang gửi" là trạng thái của nút ghi, không phải của màn | GĐ 1 (bước 5) |
| Lỗi API có kiểu | `httpClient` → `ApiError` có `code`; câu tiếng Việt ở `errorMessages.ts` | Thông báo lỗi ở một chỗ | GĐ 1 |
| Khoá truy vấn | `queryKeys.ts` mỗi feature | Làm mới đúng dữ liệu sau khi ghi | GĐ 1 |
| Reducer | Đơn đang nhập; hành động là union có tên | Hàm thuần, test không cần giao diện | GĐ 2 |
| Outbox trên máy | Hàng chờ đơn ngoại tuyến | Ghi xuống máy trước khi gửi, chỉ gỡ khi máy chủ xác nhận | GĐ 4 |

**Không dùng:** MediatR và pipeline behavior, AutoMapper, `IRepository<T>`, Specification, sự kiện cho tiền, nợ, quỹ, kho, `FundLedger`, kiểu bọc `Money`/`Quantity`/`Percent`, id có kiểu riêng, transaction tự động qua endpoint filter hay decorator, mẫu State mỗi trạng thái một lớp, lớp handler cơ sở chung.

## 5. Transaction, khoá và chống trùng

**`IUnitOfWork`** có đúng hai hàm:

- `RunInTransactionAsync`: mở transaction, chạy use case, lưu lần cuối, commit. Gọi lồng nhau thì báo lỗi.
- `SaveChangesAsync`: lấy id giữa chừng cho giao dịch quỹ, biến động kho, nhật ký. **Chưa commit.**

Chỉ use case ngoài cùng gọi `RunInTransactionAsync`. "Huỷ và tạo lại" là một handler, không gọi hai handler. Mức cô lập Read Committed, khoá trước rồi mới nạp entity.

**Thứ tự khoá**, giữ thứ tự đơn → khách → sản phẩm ở 16.2. Mỗi use case chỉ lấy các bậc mình cần, không đi ngược:

1. Mã chống trùng (`pg_advisory_xact_lock` dạng hai số: loại mã và giá trị băm của mã). Với đơn hàng là `ClientOrderId`, vì đơn mới chưa có dòng để khoá. Hàm băm chốt ở bước 4 cùng `database-reviewer`.
2. `PendingOrder`.
3. Đơn, theo id.
4. Phiếu: phiếu thu nợ, phiếu kho, rồi phiếu quỹ; mỗi loại theo id.
5. Khách.
6. Sản phẩm, theo id.
7. Người dùng, theo id. Chỉ đăng nhập và quản lý người dùng cần.
8. Bộ đếm mã: mọi mã của một transaction cấp trong **một lần gọi** `ICodeGenerator`, theo thứ tự loại mã cố định.

- Lưu tạm, thanh toán, nhận đơn ngoại tuyến và xử lý đơn vướng đều lấy khoá 1. Xử lý đơn vướng dùng `ClientOrderId` **gốc** của đơn chờ.
- Cùng `PaymentAttemptId` nhưng khác `ClientOrderId` là lỗi phía app: ràng buộc không trùng chặn, trả mã lỗi rõ.
- **Kiểu khoá:** đơn dùng `FOR UPDATE` theo 16.2. Phiếu, khách, sản phẩm, người dùng dùng `FOR NO KEY UPDATE`, để không chặn việc kiểm tra khoá ngoại khi máy khác ghi dòng hàng hay nhật ký.
- **Huỷ phiếu:** khoá xong mới đọc trạng thái. Phiếu đã huỷ thì trả trạng thái hiện tại, không ghi thêm (N33).
  - Phiếu thu nợ: đọc id đơn được phân bổ → khoá các đơn → khoá phiếu → khoá khách, để không chạy đua với huỷ hoá đơn (6.5, quy tắc 4).
  - Phiếu nhập: khoá phiếu kho → phiếu chi đi kèm → sản phẩm.
  - Chuyển quỹ: khoá cả hai đầu theo id.
- **Hình thức thanh toán** (thêm 06/12/2026, rà giai đoạn 2): thanh toán khoá `FOR KEY SHARE` các hình thức dùng trong đơn trước khi đọc loại và tài khoản; sửa hình thức lấy khoá cài đặt quỹ rồi khoá dòng hình thức `FOR UPDATE` trước khi xem đã có khoản thu chưa. Hai kiểu khoá chặn nhau, nên không đổi được loại của hình thức đang được dùng để thu (M20); các lần thanh toán không chờ nhau. Việc sửa hình thức không khoá đơn, khách hay sản phẩm, nên không tạo vòng chờ với các bậc trên. Quỹ (ngừng dùng, đổi mặc định đúng lúc thanh toán) chưa khoá: chấp nhận, tiền vẫn ghi đúng vào một quỹ có thật.
- **Khoá người dùng:** khoá dòng của mọi chủ tiệm đang hoạt động và người bị khoá trong **một câu lệnh, theo id**, rồi mới đếm. Nhờ vậy luôn còn ít nhất một chủ tiệm (N34).

**Chống trùng.** Use case nào cũng khoá mã trước, rồi tìm bản đã ghi:

| Việc | Đã có bản ghi cùng mã |
|---|---|
| Thanh toán | Theo 7 bước mục 4.3, dùng `PaymentAttemptId` |
| Lưu tạm | `ClientOrderId` giữ suốt đời đơn nên **không** mặc nhiên là gửi lại. Đơn không còn lưu tạm: từ chối, báo trạng thái mới. Nội dung giống hệt: coi là thành công. Khác nội dung: đúng phiên bản thì lưu và tăng phiên bản, sai thì từ chối (N32) |
| Thu nợ, phiếu kho, phiếu quỹ | Qua `IdempotencyCheck`. Giống hệt: trả kết quả cũ (NT19). Khác: từ chối (`Conflict`), kèm mã phiếu đã ghi (N31) |

- "Giống hệt" là so dữ liệu người dùng gửi, sau khi chuẩn hoá (cắt khoảng trắng, số lẻ). Không so phần máy chủ tự tính như mã phiếu, giờ, tồn sổ. Thu nợ so cả `allocation_mode` (T14): `OLDEST_FIRST` thì không so phần chia vào từng hoá đơn, vì máy chủ tự tính; `SINGLE_INVOICE` thì so cả hoá đơn được chọn.
- Sau khi bị từ chối vì khác nội dung, app chỉ sinh mã mới khi người dùng chủ động tạo phiếu khác.
- Ràng buộc không trùng ở PostgreSQL là lớp cuối. Hai dòng của một lần chuyển quỹ cùng mã, nên ràng buộc là (mã, chiều).

**Chạy lại:** `UnitOfWork` chỉ chạy lại khi deadlock (`40P01`), có giới hạn, xoá ChangeTracker trước mỗi lần. Dò cả `InnerException` vì EF Core có thể bọc lỗi. Không bật `EnableRetryOnFailure`. Vi phạm ràng buộc đã biết (trùng tên thư mục, tên đăng nhập) đổi thành `BusinessRuleException` loại `Conflict`; ràng buộc lạ để 500.

**Thanh toán** tách ba phần:

| Phần | Lớp | Việc |
|---|---|---|
| `CheckoutPolicy` | `Domain` | Bước 1–6 mục 4.3, trả `Proceed`, `Replay` hoặc `Reject` |
| `InvoiceCalculator` | `Domain` | Tính lại tiền, trả `InvoiceDraft` hoặc lý do: lệch tiền, quỹ hay hình thức ngừng dùng, giờ bán sai |
| `InvoiceWriter` | `Application` | Cấp mọi mã một lần, ghi hoá đơn, phiếu thu (`FundEntry.ForSale`), số nợ, kho, nhật ký. Không từ chối nghiệp vụ |

```csharp
public Task<CheckoutResult> HandleAsync(CheckoutCommand command, CancellationToken ct) =>
    unitOfWork.RunInTransactionAsync(async token =>
    {
        await rowLocks.LockIdempotencyKeyAsync(IdempotencyKind.Order, command.ClientOrderId, token);
        await carWashLocks.LockPendingOrderAsync(command.ClientOrderId, token);
        await carWashLocks.LockOrderAsync(command.ClientOrderId, token);
        if (command.HasDebt)
            await carWashLocks.LockCustomerAsync(command.CustomerId, token);

        var state = await checkoutStates.LoadAsync(command, token); // đơn chờ, đơn, khách

        // Mục 4.3, bước 1–6
        var decision = CheckoutPolicy.Decide(state, command.ToAttempt(), actor);
        if (decision.IsReplay)
            return await checkoutResults.LoadAsync(decision, token);
        decision.ThrowIfRejected();

        // Mục 4.3, bước 7
        var productIds = state.CollectProductIds(command);
        await carWashLocks.LockProductsAsync(productIds, token);
        var pricing = await checkoutStates.LoadPricingAsync(productIds, command, token); // sản phẩm, quỹ, hình thức

        var draft = InvoiceCalculator.Calculate(state, pricing, command.ToAttempt(), timeProvider.GetUtcNow());
        draft.ThrowIfRejected();
        return await invoiceWriter.WriteAsync(draft, token);
    }, ct);
```

- `ReceiveOfflineOrderHandler` dùng lại cả ba phần, nhưng đổi lý do từ chối thành `PendingOrder` theo 4.10 thay vì ném lỗi.
- Không tìm thấy khách là lỗi riêng, xét **sau** bước 1–5 để không chặn gửi lại.
- Số nợ điện thoại gửi phải bằng số nợ tính lại, lệch thì từ chối (NT17).
- `actor` gồm người bán và người gửi, vì gửi hộ có hai người khác nhau.
- Giá lấy theo quy tắc 11 mục 6.1, không lấy lại giá hiện tại của sản phẩm.

**Thu nợ:** khoá mã chống trùng → đọc id đơn còn nợ → khoá đơn theo id → khoá khách → đọc lại số nợ → chia. Số nợ đã đổi thì xử lý như M22. Số nợ không lưu cột riêng, tính theo 6.5.

## 6. API, quyền và lỗi

- Minimal API; mỗi phân hệ một file `...Endpoints.cs` và một `MapGroup`: của CarWash ở `CarWash.Api`, của `Auth`, `Settings` ở `AppManagers.Host`.
- API của CarWash có tiền tố `/api/car-wash`, khai ở **một chỗ** trong `MapCarWashEndpoints()`. Phần chung: `/api/auth`, `/api/users`, `/api/settings`, `/api/audit-logs` (chỉ chủ tiệm, chỉ đọc), `/api/health`.
- Quyền theo vai trò ở `Api` và `Host`; quyền theo dữ liệu (hoá đơn hôm nay, khách được nợ) ở `Application`.
- Mặc định bắt buộc đăng nhập (`FallbackPolicy`); phần riêng dùng policy `Owner`. Một test so toàn bộ endpoint với bảng 2.2.
- Xác thực: handler nhỏ đọc cookie, bảng `user_sessions` chỉ lưu SHA-256; mật khẩu dùng `PasswordHasher` có sẵn, đặt sau interface. Yêu cầu ghi phải kiểm tra `Origin`; lúc lập trình chấp nhận địa chỉ của Vite. App chạy sau Caddy nên cấu hình `ForwardedHeaders` và chỉ tin địa chỉ của Caddy.
- `/api/car-wash/sales/catalog` không có giá vốn; `/api/car-wash/products` chỉ cho chủ tiệm. API đơn hàng không có giá vốn cho cả hai vai trò. Một test quét JSON mọi endpoint bằng phiên thu ngân (NT20).
- Lỗi theo ProblemDetails, có trường `code` ổn định; dữ liệu kèm của `BusinessRuleException` ghi thành extension. `Kind` đổi sang 400, 403, 404, 409 ở **một chỗ**.
- Thanh toán bị từ chối chỉ ghi log kỹ thuật, không có thông tin khách.
- API chỉ thêm trường, không phá bản app liền trước.

## 7. Đặt tên và JSON

Code, thư mục, bảng, cột và giá trị enum dùng **tiếng Anh**; tiếng Việt để giải thích và hiện trên giao diện. Từ vựng ở [.claude/glossary.md](../.claude/glossary.md).

| Nơi | Quy tắc | Ví dụ |
|---|---|---|
| C# | PascalCase | `Order.PaymentAttemptId` |
| Bảng, cột | snake_case, bảng số nhiều | `orders.payment_attempt_id` |
| API | gạch nối, số nhiều | `/api/car-wash/orders/{id}/cancel` |
| JSON, TypeScript | camelCase | `paymentAttemptId` |
| Enum trong DB, JSON | CHỮ_HOA | `DRAFT` |
| React | PascalCase; hook có `use` | `CheckoutPage.tsx`, `useSyncQueue` |

**JSON:**

- Tiền là số nguyên. `httpClient` của React đổi sang `bigint` khi tính.
- Số lượng, phần trăm và giá vốn đơn vị (`decimal(15,4)`, chỉ chủ tiệm nhận) là chuỗi (`"5.5"`), để không qua số thực. Bộ chuyển JSON đặt ở `Host`.
- React tính xem trước bằng số nguyên phần nghìn và `BigInt`; phần nghìn đủ cho số lượng 3 số lẻ và phần trăm 2 số lẻ.

## 8. Frontend

```text
frontend/
├─ src/
│  ├─ app/               # routes, layout, composition.ts (nối phần thật)
│  ├─ features/
│  │  ├─ auth/  settings/   # phần chung
│  │  └─ car-wash/
│  │     ├─ sales/          # domain/ application/ infrastructure/ ui/
│  │     ├─ offline-sync/   # domain/ application/ infrastructure/ ui/
│  │     └─ catalog/        # ui/ và api.ts
│  ├─ calculations/      # nơi duy nhất tính tiền, BigInt
│  ├─ storage/           # nơi duy nhất mở và nâng cấp IndexedDB (giai đoạn 2)
│  ├─ shared/            # httpClient, ApiError, ScreenState, UI chung, định dạng
│  └─ sw.ts              # giai đoạn 2
└─ e2e/
```

**Chiều phụ thuộc trong feature phức tạp** (`sales`, `offline-sync`):

```mermaid
flowchart LR
  ui --> application
  application --> domain
  infrastructure --> application
  infrastructure --> domain
```

- `application` khai kiểu `QueueStore`, `SendOrder`, `Clock`; `composition.ts` lắp phần thật, test lắp phần giả.
- Feature đơn giản chỉ có `ui` và `api.ts`. Chỉ tạo thư mục lớp khi có file.
- `auth`, `settings`, `shared` **không import `car-wash`**. `auth` khai kiểu `LogoutGuard` (còn đơn chờ thì chưa cho đăng xuất) và `LocalDataCleaner` (xoá dữ liệu bán hàng trên máy); `car-wash` hiện thực, `app/composition.ts` nối lại.
- M20 do `app/` lắp: `settings` góp Thông tin tiệm, Người dùng, Nhật ký; `car-wash` góp Hình thức thanh toán, Tài khoản và quỹ.
- `sales` dùng `offline-sync` chỉ qua `index.ts`, không có chiều ngược lại. M25 quay về M06 bằng đường dẫn.
- `offline-sync` sở hữu kiểu nội dung đơn trong hàng chờ, có số phiên bản. Nâng cấp IndexedDB không xoá kho để tạo lại.
- ESLint chặn import sai chiều, cả đường tương đối và alias; mỗi luật có một ca thử import sai. Khó bảo trì thì dùng `eslint-plugin-boundaries` (tra giấy phép).
- Dữ liệu máy chủ: TanStack Query, chỉ trong bộ nhớ. Đơn đang nhập: reducer và IndexedDB.
- Lúc lập trình, Vite chuyển `/api` sang `Host` (proxy), không cần CORS.
- Giai đoạn 2 cần service worker lưu vỏ app và đơn đang nhập (F38). Hàng chờ bán ngoại tuyến ở giai đoạn 4. Service worker không lưu `/api/*`; bản mới không tự thay khi đang bán.

## 9. Thư viện

Giấy phép ghi theo hiểu biết, **phải tra lại khi cài**. Gói Microsoft, EF Core, Npgsql ghim 10.0.x.

| Phần | Gói |
|---|---|
| Backend | Npgsql.EntityFrameworkCore.PostgreSQL (PostgreSQL), EF Core Design (MIT), Microsoft.Extensions.Identity.Core cho `PasswordHasher` (MIT), BannedApiAnalyzers (MIT). `Domain` không có gói chạy nào |
| Test C# | xunit.v3 (Apache-2.0), Mvc.Testing (MIT), Testcontainers.PostgreSql (MIT), ArchUnitNET (tra khi cài, dự kiến Apache-2.0) |
| Frontend | react, react-router, @tanstack/react-query (MIT); giai đoạn 2: idb (ISC), vite-plugin-pwa (MIT) |
| Test, build | Vite, Vitest, Testing Library, jsdom, ESLint (MIT), TypeScript, Playwright, fake-indexeddb (Apache-2.0) |
| HTTPS | Caddy trong container (Apache-2.0) |

Chưa xác minh: vite-plugin-pwa với bản Vite sẽ dùng; `dotnet test` với xUnit v3; Testcontainers trên máy này; điều khoản Docker Desktop; bộ nhớ trên VPS 2 GB.

## 10. Migration và dữ liệu thật

- Migration chạy bằng lệnh riêng (`migrate`), không tự chạy khi mở app. Bộ thật: ngoài giờ bán, sao lưu trước.
- Tạo migration bằng một script trong repo, luôn chỉ định `--project AppManagers.Infrastructure --startup-project AppManagers.Host`. Test kiểm tra model khớp snapshot và có đủ 21 bảng.
- 11 dòng `counters` (mỗi loại mã một dòng) tạo trong migration, vì là cấu trúc, không phải dữ liệu của tiệm.
- Lệnh `init` (dữ liệu 9.5, chủ tiệm đầu tiên; chỉ khi DB trống) và `reset-password`. Hai lệnh này gọi use case để kết thúc phiên và ghi nhật ký; chỉ `migrate` chạm `Infrastructure`.
- Sao lưu liên tục (WAL, 16.5): chọn pgBackRest hoặc WAL-G và chốt image PostgreSQL trước giai đoạn 5. Cấu hình ở `deploy/`, khoá để ngoài repo.
- Image của app có ICU và tzdata, không bật `InvariantGlobalization`, để `DiacriticsRemover` và múi giờ `Asia/Ho_Chi_Minh` chạy đúng.

| | Thử | Thật |
|---|---|---|
| Nơi đặt | Trong repo | Thư mục riêng ngoài repo |
| Tên Compose, DB | `app-managers-dev`, `app_managers_dev` | `app-managers-prod`, `app_managers_prod` |
| Cổng PostgreSQL | `127.0.0.1:54321` | Không mở |
| HTTPS | 8443 | 443 |
| Volume | Thường | `external: true` để `down -v` không xoá |

Test C# tự tạo container riêng, không đọc chuỗi kết nối của máy. Playwright dùng DB `app_managers_e2e`.

## 11. Các bước giai đoạn 1

| Bước | Làm | Kiểm tra |
|---|---|---|
| 1 | `.gitignore`, `.dockerignore`, 7 project ở mục 1, `UnitTests`, analyzer và `BannedSymbols.txt`, React trống với proxy Vite, ESLint, Prettier, `/api/health` | Build, test, lint qua; cố ý tham chiếu sai, kể cả bắc cầu, thì báo lỗi; dùng `double` hay `Math.Round` thì báo lỗi; `Api` dùng được trạng thái dạng chuỗi mà không tham chiếu `Domain`; `AddValidation()` kiểm tra được kiểu ở project khác và trả lỗi có `code` |
| 2 | Bật Docker. Dockerfile (ICU, tzdata), Compose bộ thử, Caddy, `IntegrationTests` với Testcontainers | Mở được qua HTTPS; API sai đường dẫn trả 404 JSON; app sau Caddy nhận đúng địa chỉ gốc; múi giờ Việt Nam và bỏ dấu đúng trong container |
| 3 | Bổ sung đủ tên cột vào từ vựng; 21 bảng, `counters`, ràng buộc `CHECK` theo loại giao dịch quỹ, migration đầu, `migrate`, test ranh giới module và phân hệ | Test tên bảng, cột theo từ vựng; script migration chạy từ `Host`, model khớp snapshot; ràng buộc theo 9.3; `database-reviewer` |
| 4 | `UnitOfWork`, `RowLocks`, `CodeGenerator`, `AuditLogger`, `VietnamClock`, `DiacriticsRemover`, `init`; `ICurrentUser` cho lệnh dòng lệnh: nguồn `ADMIN` (T3) | Cấp mã song song không trùng; deadlock thì chạy lại; khoá mã chống trùng chặn được hai lần ghi song song; biên 00:00; `database-reviewer` xem hàm băm khoá |
| 5 | Vỏ React: khung menu theo vai trò, `httpClient` và `ApiError`, `ScreenState` | 360 px, chữ 130%; đủ trạng thái lỗi và mất mạng |
| 6 | Đăng nhập, phiên, quyền, M01, `reset-password` | TC F01; sai 5 lần, cả khi gửi song song; `Origin` lạ bị chặn; `security-auditor` |
| 7 | Cài đặt, người dùng, màn xem nhật ký (M20) | TC F37, F36; hai chủ tiệm khoá nhau song song vẫn còn một người; thu ngân không xem được nhật ký |
| 8 | Thư mục 2 cấp (M10) | F03, F04, F39 |
| 9 | `MoneyRounding`, giá sau giảm (C# và React), sản phẩm (M11) gồm F05, F06, F07, F08; ảnh sản phẩm (P3) hoãn | Tạo đủ thư mục và sản phẩm mẫu; thu ngân gọi thẳng API bị chặn |
| 10 | Rà giai đoạn | Điện thoại thật qua HTTPS; các agent rà soát |

Đầu giai đoạn 2, thử với PostgreSQL thật trước khi làm màn hình: hai lần thanh toán cùng một đơn mới; Lưu tạm song song Hoàn tất, với dòng hàng ngược thứ tự id; Lưu tạm lần hai có sửa không bị mất.

Đầu giai đoạn 3, thử tương tự: hai lần huỷ cùng một phiếu nhập chỉ trừ kho một lần; huỷ phiếu thu nợ song song huỷ hoá đơn; cùng mã chống trùng nhưng khác số tiền thì bị từ chối.

## 12. Đã loại

| Phương án | Xem lại khi |
|---|---|
| Một project, hoặc hai project `Domain` và `Api` | Người dùng đổi ý vì Clean Architecture tốn công hơn lợi ích |
| `IRepository<T>` chung, MediatR, AutoMapper, Specification | Không dự kiến |
| Kiểu bọc `Money`, `Quantity`, `Percent` | Analyzer không chặn được lỗi trộn đơn vị đã gặp thật |
| `FundLedger` | Số dư quỹ phải lưu cố định |
| Id có kiểu riêng (`OrderId`, `ProductId`) | Gặp lỗi truyền nhầm id, nhất là ở hàm khoá |
| Transaction tự động qua endpoint filter, decorator | Không dự kiến: thứ tự khoá phải nằm trong use case |
| Mẫu State mỗi trạng thái một lớp | Một entity có nhiều trạng thái và quy tắc khác nhau theo trạng thái |
| `HasQueryFilter` theo `BusinessLine` ngay bản đầu | Làm mảng thứ hai |
| Table splitting `Product` và `StockItem` | Có nhiều kho |
| Phân hệ `OfflineSync` ở backend | Có thêm nguồn đơn khác, như bán online |
| Chạy lại theo tên ràng buộc chống trùng | Advisory lock gây chờ đáng kể khi đo |
| `Application` dùng thẳng `DbContext` | Interface truy vấn tăng quá nhiều, gây chậm việc |
| Modular slices, mỗi module một `DbContext` | Tài liệu bỏ yêu cầu một transaction |
| Mỗi phân hệ một project | Có nhiều nhóm cùng lập trình, hoặc cần bán kèm/không kèm phân hệ |
| CarWash mỏng, `Sales`, `Cashbook`, `Inventory` là phần chung ngay từ đầu | Làm mảng thứ hai |
| Nạp plugin lúc chạy, microservices | Có số đo hoặc nhu cầu bên thứ ba viết module |
| Tự migration khi mở app | Có sao lưu tự động bắt buộc trước cập nhật |
| ASP.NET Identity đầy đủ | Cần 2FA hoặc đăng nhập ngoài |

## 13. Quyết định và câu hỏi còn mở

**Đã chốt** (người dùng):

| # | Nội dung | Ngày |
|---|---|---|
| K1 | Clean Architecture: `Domain`, `Application`, `Infrastructure`, `Api` | 03/12 |
| K1a | Dự án `app-managers`, solution `AppManagers`; `CarWash` là module trọn gói | 04/12 |
| K1b | `AppManagers.Infrastructure`, một `AppDbContext`, tiền tố `/api/car-wash`, hai project test, một entity `Product`, không có `OfflineSync` ở backend, `Application` không có EF Core | 04/12 |
| K2 | Code và thư mục đặt tên tiếng Anh | 03/12 |
| K3 | Minimal API | 04/12 |
| K4 | `IUnitOfWork`, thứ tự khoá 8 bậc, kiểu khoá, chống trùng theo từng việc, chỉ chạy lại khi deadlock | 04/12 |
| K5 | JSON: tiền là số nguyên; số lượng, phần trăm, giá vốn đơn vị là chuỗi | 04/12 |
| K6 | Migration bằng lệnh riêng; bộ thật ngoài repo; Caddy | 04/12 |
| K7 | Danh sách thư viện ở mục 9, tra giấy phép khi cài | 04/12 |
| K8 | Bảng, cột, giá trị enum tiếng Anh | 04/12 |
| K9 | Mở rộng ở mục 3: chỉ giữ cột `business_line`, chưa có bộ lọc | 04/12 |
| K10 | Cùng mã chống trùng khác nội dung thì từ chối, cho xem phiếu đã ghi (N31) | 04/12 |
| K11 | Màn xem nhật ký làm ở bước 7 | 04/12 |
| K12 | Mẫu thiết kế ở mục 4: analyzer thay kiểu bọc tiền; factory thay `FundLedger` | 04/12 |

**Câu hỏi còn mở.** Không phải việc sửa tài liệu; hỏi khi làm tới bước ở cột cuối.

| # | Vấn đề | Khuyến nghị | Cần trước |
|---|---|---|---|
| T1 | Giai đoạn 0 chưa xong (chủ tiệm chưa duyệt giao diện, N30) | Làm nền tảng song song; giai đoạn 1 không phụ thuộc M03–M06 | Bước 1 |
| T2 | Chưa nói ai tạo chủ tiệm đầu tiên | Lệnh `init` trên máy chủ | Bước 4 |
| T3 | `nhat_ky.nguoi_dung_id` bắt buộc, nhưng lệnh của admin không có người dùng | **Đã chốt 04/12:** thêm `nhat_ky.nguon` (người dùng, admin, hệ thống); `nguoi_dung_id` trống khi admin hoặc hệ thống. Tài liệu 1.10 | Bước 3 |
| T14 | Thu nợ "tự chia" hay "chọn hoá đơn": `phieu_thu_no` (9.3) chưa có cột lưu cách chia, nên không so được khi gửi lại | **Đã chốt 04/12:** thêm `phieu_thu_no.cach_tru` (cũ nhất trước, một hoá đơn). Tài liệu 1.10 | Bước 3 |
| T15 | 9.5 nạp Nhớt, Nước kính với theo dõi kho bật, nhưng kho và M24 ở giai đoạn 3 (T5) | **Đã chốt 05/12:** nạp với theo dõi kho tắt, bật ở giai đoạn 3. Tài liệu 1.11 | Bước 4 |
| T4 | M01 báo riêng "đã bị khoá", có thể lộ tên đăng nhập có thật (trái F01) | **Đã chốt 05/12:** chỉ báo "đã bị khoá" khi mật khẩu đúng | Bước 6 |
| T5 | M11 bật theo dõi kho thì mở M24, nhưng M24 ở giai đoạn 3 | Ẩn công tắc đến giai đoạn 3 | Bước 9 |
| T6 | Người khác đăng nhập cùng máy thì phiên cũ ra sao | **Đã chốt 05/12:** kết thúc phiên cũ, không xoá đơn trên máy | Bước 6 |
| T19 | Tên đăng nhập có phân biệt hoa thường | **Đã chốt 05/12:** không phân biệt; lưu chữ thường, "Lan" và "lan" là một | Bước 6 |
| T20 | Menu ngang của chủ tiệm (3.2) không có chỗ cho Đổi mật khẩu, Đăng xuất | **Đã chốt 05/12, sửa cùng ngày:** nút tài khoản ở góc phải (hình tròn chữ cái + tên + ▾), cho cả thu ngân; ghi vào tài liệu 1.15 (T27) | Bước 6 |
| T7 | Giá đơn trực tuyến khác giá hiện tại: chưa nói có ghi nhật ký | **Đã chốt 06/12:** không ghi nhật ký | Giai đoạn 2 |
| T8 | Cột "Xong khi" giai đoạn 2 thiếu nhiều TC | Làm theo khuyến nghị (06/12): kiểm tra mọi TC của F trong giai đoạn | Giai đoạn 2 |
| T13 | Thu ngân gửi lại thanh toán sang hôm sau: 4.3 trả hoá đơn cũ, 2.2 không cho xem hoá đơn ngày khác | **Đã chốt 06/12:** trả đủ hoá đơn cho đúng người đã thu. Tài liệu 1.20 (T40) | Giai đoạn 2 |
| T9 | Làm tròn số âm: 6.1 và 16.2 có thể hiểu khác nhau | Theo 16.2, ghi rõ ở 6.1 | Giai đoạn 3 |
| T10 | 4.10 quy tắc 5: "ở tương lai", "cũ hơn 7 ngày" so với mốc nào | Hỏi, không tự đặt | Giai đoạn 4 |
| T11 | 4.3 nói từ chối, 4.10 nói đơn ngoại tuyến vào Chờ xử lý | Ghi rõ ở 4.3: đơn ngoại tuyến theo 4.10 | Giai đoạn 4 |
| T12 | Lệnh xoá dữ liệu thử không có cách tự chặn khi đã dùng thật | Bắt gõ tên DB và có bản sao lưu mới | Giai đoạn 5 |

**Máy lập trình:** .NET SDK 10.0.404, Node 22.14.0, npm 10.9.2. Docker Desktop **không chạy** lúc kiểm tra; cần bật trước bước 2.
