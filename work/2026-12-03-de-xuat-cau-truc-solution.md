# Đề xuất cấu trúc solution

> **Đã thay bằng [thiết kế source base](2026-12-04-thiet-ke-source-base.md) ngày 04/12/2026.** File này giữ làm lịch sử, không sửa tiếp.

03/12/2026 · Trạng thái: **chờ chốt**, chưa tạo project. Nguồn: `system-architect`, đã đối chiếu với tài liệu 1.9.

**Phạm vi:** chỉ thiết kế source base. Người dùng yêu cầu **không sửa** tài liệu trong `tai-lieu-thiet-ke/` (03/12/2026). Ngoại lệ: ngày 04/12/2026 người dùng đồng ý thêm N31–N34 vào tài liệu, lên phiên bản 1.9.

## 1. Cấu trúc

Người dùng chốt ngày 03/12/2026: backend theo **Clean Architecture**, phụ thuộc đúng chiều. Chốt thêm ngày 04/12/2026: dự án tên `app-managers`, solution `AppManagers`; **CarWash là một module trọn gói, có bộ project riêng**. Vẫn là một ứng dụng, một cơ sở dữ liệu, một `AppDbContext`. Đã sửa theo [rà soát 03/12](2026-12-03-ra-soat-source-base.md) và [rà soát 04/12](2026-12-04-ra-soat-thiet-ke-app-managers.md).

Cách gọi: **module** là một mảng quản lý có bộ project riêng (`CarWash`). **Phân hệ** là thư mục bên trong (`Sales`, `Cashbook`...).

```text
app-managers/
├─ AppManagers.slnx  global.json  .editorconfig  .gitattributes
├─ .gitignore  .dockerignore  .env.example
├─ Dockerfile  compose.yml  compose.prod.yml
├─ backend/
│  ├─ Directory.Build.props  Directory.Packages.props  BannedSymbols.txt
│  ├─ src/
│  │  ├─ AppManagers.Host/               # app chạy chính: Program.cs, cookie auth, CurrentUser, ProblemDetails
│  │  │  ├─ Auth/ Settings/              # endpoint của phần chung
│  │  │  └─ Commands/                    # migrate, init, reset-password
│  │  ├─ AppManagers.Shared/             # phần chung, không có EF Core, ASP.NET
│  │  │  ├─ Common/                      # MoneyRounding, VietnamClock, DiacriticsRemover, BusinessRuleException
│  │  │  ├─ Abstractions/                # IUnitOfWork, IRowLocks, ICurrentUser, ICodeGenerator, IAuditLogger, IInitialDataSeeder
│  │  │  ├─ Records/                     # Counter, AuditLog; Domain của module không dùng
│  │  │  └─ Auth/ Settings/              # mỗi phân hệ có Domain/ và Application/
│  │  ├─ AppManagers.Infrastructure/     # hiện thực phần chung
│  │  │  ├─ Persistence/                 # AppDbContext, UnitOfWork, Migrations; EF của Records, Auth, Settings
│  │  │  ├─ Security/                    # mã hoá mật khẩu
│  │  │  └─ Integrations/                # Email... (khi cần, mục 1.3)
│  │  └─ Modules/
│  │     └─ CarWash/
│  │        ├─ CarWash.Domain/           # entity, công thức, quy tắc
│  │        │  ├─ Common/                # BusinessLine (chỉ CAR_WASH)
│  │        │  └─ Catalog/ Sales/ Cashbook/ Receivables/ Inventory/
│  │        ├─ CarWash.Application/      # use case và interface mà use case cần
│  │        │  ├─ Abstractions/          # ICarWashRowLocks
│  │        │  └─ Catalog/ Sales/ ...  Reports/
│  │        ├─ CarWash.Infrastructure/   # Configurations, Repositories, Queries, CarWashRowLocks
│  │        └─ CarWash.Api/              # endpoint /api/car-wash/...
│  └─ tests/
│     ├─ AppManagers.UnitTests/          # Domain, hàm thuần; Architecture/ kiểm tra chiều phụ thuộc
│     └─ AppManagers.IntegrationTests/   # handler, HTTP với PostgreSQL thật
├─ frontend/                             # mục 5
├─ shared-test-cases/                    # JSON ví dụ 6.2, C# và React cùng đọc
└─ deploy/                               # Caddyfile, script cập nhật, sao lưu
```

**Chiều phụ thuộc** (mũi tên là "tham chiếu tới"):

```mermaid
flowchart TD
  Host[AppManagers.Host] --> Api[CarWash.Api]
  Host -.chỉ Program.cs và lệnh migrate.-> Infrastructure[CarWash.Infrastructure]
  Host -.chỉ Program.cs và lệnh migrate.-> SharedInfrastructure[AppManagers.Infrastructure]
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
- .NET cho tham chiếu bắc cầu, nên đặt `DisableTransitiveProjectReferences` trong `Directory.Build.props` và khai đủ tham chiếu trực tiếp như sơ đồ. Giới hạn không kiểm tra được lúc build thì dùng test kiến trúc: `Host` chỉ chạm `Infrastructure` ở `Program.cs` và `migrate`, `CarWash.Domain` chỉ dùng `Shared.Common`. Kiểu `Application` trả ra không được lộ kiểu của `Domain`, vì `CarWash.Api` không tham chiếu `Domain`. Thử cả build lẫn chạy ở bước 1.
- `AppManagers.Infrastructure` là project riêng vì nếu đặt EF Core trong `Shared` thì `CarWash.Domain` cũng phụ thuộc EF Core.
- **Một `AppDbContext`** để giữ một transaction. Module đăng ký assembly chứa cấu hình EF của mình; repository dùng `dbContext.Set<Order>()`. Migration lưu ở `AppManagers.Infrastructure`, nhưng **luôn tạo với project khởi động là `Host`**, nơi nạp đủ mọi module; chạy từ project khác có thể sinh migration xoá bảng. Dùng một script cố định (mục 7).
- `IRowLocks` (Shared) khoá mã chống trùng và người dùng. `ICarWashRowLocks` kế thừa nó, thêm đơn chờ, đơn, phiếu, khách, sản phẩm.
- `init`: một use case ở `Shared` mở transaction rồi gọi lần lượt các `IInitialDataSeeder`. CarWash nạp thư mục, sản phẩm, quỹ, hình thức thanh toán (mục 9.5).
- Trong phần chung, test kiến trúc kiểm tra `Auth/Domain`, `Settings/Domain` không dùng `Application` hay `Abstractions`.

Bảng dưới áp dụng cho bộ project của module. Phần chung theo cùng quy tắc: `Shared` như `Domain` và `Application`, `AppManagers.Infrastructure` như `Infrastructure`, `Host` như `Api`.

| Lớp | Chứa | Không được có |
|---|---|---|
| `Domain` | Entity, trạng thái, công thức tiền và giá vốn, `CheckoutPolicy`, `InvoiceCalculator` | Gói ngoài, EF Core, ASP.NET, giờ hệ thống |
| `Application` | Use case, thứ tự khoá, quyền theo dữ liệu, kiểu vào và ra, interface | EF Core, Npgsql, `HttpContext` |
| `Infrastructure` | EF Core, SQL khoá dòng; riêng phần chung thêm migration, mã hoá mật khẩu, dịch vụ ngoài | Quy tắc nghiệp vụ |
| `Api` | Định tuyến, quyền theo vai trò; riêng `Host` thêm cookie, đổi lỗi thành ProblemDetails | Công thức, `AppDbContext` trong endpoint |

**Quy ước thiết kế:**

- **Use case** là lớp thường, tiêm thẳng vào endpoint, không dùng MediatR. Luồng phức tạp mỗi lớp một việc (`CheckoutHandler`). CRUD đơn giản gom một lớp cho mỗi aggregate (`CategoryService`).
- **Đọc:** mỗi phân hệ một interface truy vấn (`ISalesQueries`), trả thẳng kiểu kết quả; tách khi quá lớn. Endpoint được gọi thẳng interface này khi quyền chỉ theo vai trò. Có quyền theo dữ liệu, như thu ngân chỉ xem hôm nay, thì phải qua use case.
- **Repository** theo từng aggregate, chỉ nạp và thêm, không khoá, không tự lưu. Không có `IRepository<T>` chung, không trả `IQueryable`.
- **Khoá** chỉ qua `IRowLocks` và `ICarWashRowLocks`.
- **Entity dùng chung cho nghiệp vụ và EF**, `private set`, đổi trạng thái qua phương thức. Cấu hình EF ở `Infrastructure`. Entity khác phân hệ nối bằng id, không có navigation.
- **Không trả entity ra API.** Kiểu ra của `Application` dùng luôn cho JSON; chỉ chép sang DTO khác khi phải giữ tương thích bản app cũ. Thu ngân có kiểu riêng, không có giá vốn.
- **Interface** chỉ tạo khi phần hiện thực cần thứ `Application` không được tham chiếu. `ICurrentUser` hiện thực ở `Host`.
- **Lỗi nghiệp vụ:** `BusinessRuleException` có `Code` và `Kind` (`Invalid`, `Forbidden`, `NotFound`, `Conflict`), không chứa mã HTTP. Ném lỗi nghĩa là **không lưu gì**.
- **Từ chối nhưng vẫn phải lưu** thì trả kết quả và commit: đăng nhập sai (tăng số lần sai, ghi nhật ký), đơn ngoại tuyến vào Chờ xử lý.
- **Xoá sản phẩm:** máy khác vừa thêm vào đơn thì khoá ngoại chặn; đổi đúng lỗi này thành `Conflict`, không để 500.
- **Kiểm tra dữ liệu:** hình thức (trống, độ dài) ở `Api`; quy tắc ở `Domain`; không trùng có thêm ràng buộc PostgreSQL.
- Giờ lấy qua `TimeProvider` ở `Application` rồi truyền vào `Domain`.

Không tạo trước thư mục use case của giai đoạn sau. Entity tạo đủ ngay giai đoạn 1 vì phải có đủ bảng (mục 13.1), nhưng chỉ có thuộc tính và cấu hình EF; phương thức viết khi làm use case.

Bổ sung `.gitignore` trước khi tạo project: `backend/src/AppManagers.Host/wwwroot/`, `**/playwright/.auth/`, `*.sql.gz`, `compose.override.yaml`, `docker-compose.override.yaml`. `.dockerignore` chặn `.env*`, `secrets`, `backups`, `.git`, `node_modules`, `bin`, `obj`.

### 1.1 Module và phân hệ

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

**Thêm module mới** (như `Cafe`): tách phần dùng chung trước (mục 1.2), tạo `Modules/Cafe/` với 4 project tương tự, rồi thêm `AddCafeModule()` và `MapCafeEndpoints()` vào `Program.cs`. CarWash đăng ký bằng `AddCarWashModule()` và `MapCarWashEndpoints()`. Các module không tham chiếu thẳng nhau.

**Không chép `Sales`, `Cashbook`, `Inventory` thành bản thứ hai.**

### 1.2 Các mảng có thể thêm sau

Người dùng nêu ngày 03/12/2026: quản lý cà phê, quản lý kho và bán vật tư, quản lý và bán đồ gia dụng. **Chỉ chuẩn bị cấu trúc, chưa làm ở bản đầu.**

| Mảng | `BusinessLine` | Dùng lại | Phần mới, tên dự kiến |
|---|---|---|---|
| Cà phê | `CAFE` | Catalog, Sales, Cashbook, Inventory, Reports | `Cafe`: bàn, pha chế. `Recipes`: định mức nguyên liệu |
| Kho, bán vật tư | `SUPPLIES` | Như trên, thêm Receivables | `Suppliers`: nhà cung cấp, nợ phải trả. Nhiều kho: mở rộng `Inventory` |
| Đồ gia dụng | `HOME_APPLIANCES` | Như trên, thêm Receivables | `Warranty`: số sê-ri, bảo hành |

**Đánh đổi của CarWash trọn gói:** `Catalog`, `Sales`, `Cashbook`, `Receivables`, `Inventory`, `Reports` đang nằm trong `CarWash`. Khi làm mảng thứ hai, phải tách phần cả hai cùng dùng ra ngoài trước, rồi mới viết mảng mới. Cột "Dùng lại" ở trên là phần cần tách. Bảng dữ liệu giữ nguyên, chỉ chuyển code; đường dẫn `/api/car-wash/...` phải giữ cho bản app cũ. Không tách trước khi có yêu cầu thật.

Phần mới chỉ là dự đoán; chốt khi có yêu cầu thật, kể cả việc vật tư là mảng riêng hay chỉ là thư mục của rửa xe.

```mermaid
flowchart TD
  Cafe --> Sales
  Warranty --> Sales
  Sales -.trừ nguyên liệu khi bán.-> Recipes
  Recipes --> Inventory
  Inventory --> Suppliers
  Suppliers --> Cashbook
  Sales --> Inventory
  Sales --> Cashbook
```

Quản lý bàn dựa trên đơn hàng nên phụ thuộc `Sales`. Bảo hành cũng vậy nếu nhập sê-ri sau khi bán; bắt buộc nhập lúc bán thì đảo chiều. Nhập hàng chưa trả tiền phải ghi nợ nhà cung cấp trong cùng transaction nên `Inventory` gọi `Suppliers`. Định mức phải trừ kho trong lúc thanh toán nên `Sales` gọi `Recipes`, theo mục 1.1.

**Giữ từ bản đầu, gần như không tốn thêm công:**

1. Code chỉ khai `CAR_WASH`, ở một chỗ trong `CarWash.Domain/Common`; `Shared` không biết mảng nào. Máy chủ tự gán, không nhận từ điện thoại ở bản đầu. Các giá trị ở bảng trên chỉ thêm khi làm mảng đó.
2. Lọc theo `BusinessLine` ở một chỗ bằng `HasQueryFilter` trên `Category`, `Customer`, `Order`, `Fund`. SQL thuần phải tự lọc. Bảng không có cột mảng (`FundEntry`, `Product`, `DebtReceipt`, `StockDocument`...) không được lọc tự động: danh sách và báo cáo bắt đầu từ các bảng này phải nối với quỹ, thư mục hoặc khách đã lọc; phiếu kho nối qua sản phẩm. Một test chèn dữ liệu mảng giả rồi kiểm tra danh sách, quỹ, báo cáo không lẫn.
3. Chỉ `Inventory` ghi tồn, và giá vốn của hàng đang theo dõi kho (mục 1.1). Sau này có nhiều kho thì tách bảng tồn theo kho, phần phải sửa tập trung ở đó.
4. Thông tin riêng của mảng để ở bảng riêng trỏ tới đơn hoặc dòng đơn, không thêm cột vào bảng đơn.
5. React tách theo `features/`, tải từng phần khi mở, nên thêm mảng không làm chậm màn bán hàng.

**Để sau, thêm bằng migration khi cần:**

- Phân quyền theo mảng, ví dụ thu ngân cà phê không xem đơn rửa xe. Quyền kiểm tra ở một nơi nên thêm được.
- Nhiều kho, chuyển kho; nhà cung cấp thành bảng riêng (hiện là chữ trong phiếu kho).
- Phiếu kho theo mảng: hiện suy từ sản phẩm.
- Quỹ mặc định của hình thức thanh toán theo từng mảng: bảng hình thức hiện chỉ trỏ tới một quỹ.
- Một tài khoản mặc định cho mỗi mảng: mục 9.3 hiện giới hạn một cho cả app.
- Màn chọn mảng, báo cáo gộp nhiều mảng, mã hoá đơn riêng từng mảng.

### 1.3 Tích hợp dịch vụ ngoài

Chưa làm ở bản đầu. Khi cần gửi mail, hoá đơn điện tử:

- Interface (`IEmailSender`) ở `AppManagers.Shared/Abstractions`; lớp gọi nhà cung cấp ở `AppManagers.Infrastructure/Integrations`.
- **Không gọi dịch vụ ngoài trong transaction.** Use case ghi việc cần gửi vào bảng `background_jobs` cùng transaction; `BackgroundService` trong app gửi sau, thử lại giãn dần và có giới hạn. Không cần message broker.
- Có thể gửi trùng nếu app tắt giữa chừng. Dịch vụ không được trùng, như hoá đơn điện tử, phải có mã chống trùng hoặc hỏi lại trước khi gửi lại.
- Bảng việc chỉ lưu id, không chép thông tin khách. Bí mật để trong `.env`.
- Dịch vụ gọi ngược về app, như cổng thanh toán, cần thiết kế riêng vì máy tại tiệm không mở ra Internet (mục 16.3).

### 1.4 Mẫu thiết kế

Thêm ngày 04/12/2026 theo yêu cầu người dùng. **Chờ chốt ở K12.**

Nguyên tắc: chỉ dùng mẫu giải quyết một nhu cầu có thật trong tài liệu. Mỗi mẫu có **một tên và một chỗ đặt cố định**, để đọc code biết tìm ở đâu. Không thêm mẫu "cho sau này".

**Đã có trong đề xuất, nay gọi tên thống nhất**

| Mẫu | Ở đâu | Để làm gì |
|---|---|---|
| Unit of Work | `IUnitOfWork` (mục 2) | Hoá đơn, phiếu thu, nợ, kho trong một transaction |
| Repository theo aggregate | `CarWash.Infrastructure/Repositories` | Chỉ nạp và thêm; không khoá, không lưu |
| Domain model giàu hành vi | Entity ở `Domain` | `private set`, đổi trạng thái qua phương thức |
| Policy trả quyết định | `CheckoutPolicy` | Trả `Proceed`, `Replay`, `Reject` thay cho `if` rải rác |
| Hàm thuần tính toán | `InvoiceCalculator`, `MoneyRounding` | Test bằng ví dụ 6.2–6.6, không cần cơ sở dữ liệu |
| Tách đọc và ghi (một cơ sở dữ liệu) | `I...Queries` | Đọc bằng `Select` thẳng ra kiểu kết quả, `AsNoTracking`, không nạp entity |
| Ports and adapters | `Abstractions` ↔ `Infrastructure`; `application` ↔ `infrastructure` ở React | Thay cơ sở dữ liệu, giờ, IndexedDB bằng bản giả khi test |
| Composition root | `Program.cs` (`AddCarWashModule()`), `app/composition.ts` | Nối phần thật ở một chỗ |
| Khoá bi quan theo thứ tự | `IRowLocks`, `ICarWashRowLocks` | Tránh deadlock; nhiều id khoá trong một câu lệnh, `ORDER BY id` |
| Khoá chống trùng | `pg_advisory_xact_lock` theo mã | Gửi lại không ghi hai lần |
| Transactional outbox | `background_jobs` (mục 1.3); hàng chờ đơn trên điện thoại | Không gọi bên ngoài trong transaction; không mất đơn |
| Đổi lỗi ở một chỗ | `BusinessRuleException.Kind` → ProblemDetails | Use case không biết mã HTTP |

**Thêm mới**

1. **Value object cho tiền và số:** `Money` bọc `long`; `Quantity`, `Percent` bọc `decimal`. Kiểu `readonly record struct`, đặt ở `AppManagers.Shared/Common`.
   - Vì sao: trình biên dịch chặn cộng tiền với số lượng và chặn `double`. Chỉ `Money` gọi `MoneyRounding`, nên mọi chỗ làm tròn đi qua một hàm (16.2). Đọc `Money LineAmount` biết ngay đơn vị.
   - Không có `Money * Money`. Tiền nhân số lượng hay phần trăm qua hàm có tên; làm tròn ở bước nào theo mục 6.1.
   - EF Core dùng value converter về `bigint`, `numeric`. JSON converter giữ tiền là số nguyên, số lượng và phần trăm là chuỗi (mục 4): quy tắc K5 nằm ở một chỗ.
   - React: kiểu `Dong` (brand trên `bigint`) trong `calculations/`.
2. **Máy trạng thái trong entity** `Order`, `PendingOrder`, các phiếu: mỗi entity một bảng chuyển trạng thái hợp lệ, lấy từ mục 4. `Complete()`, `Cancel()` tra bảng rồi mới đổi; sai thì `BusinessRuleException` loại `Conflict`. Một test duyệt mọi cặp trạng thái. Không dùng mẫu State kiểu mỗi trạng thái một lớp, vì mỗi entity chỉ có 2–3 trạng thái.
3. **Factory method trên entity:** tạo entity qua hàm tĩnh có tên (`Order.StartDraft(...)`, `FundEntry.ForSale(...)`); constructor không tham số để `private` cho EF. Không thể tạo entity thiếu dữ liệu bắt buộc.
4. **Một cửa ghi sổ quỹ:** giống `Inventory.StockLedger`, thêm `Cashbook.FundLedger` là nơi duy nhất tạo `FundEntry`. `Sales`, `Receivables`, `Inventory` gọi nó, không tự tạo giao dịch quỹ. Test kiến trúc chặn nơi khác. Số nợ không lưu cột riêng mà tính theo 6.5, nên chỉ cần một hàm truy vấn của `Receivables`, không cần sổ nợ.
5. **Kiểm tra chống trùng dùng chung** cho thu nợ, phiếu kho, phiếu quỹ (N31 là một luật dùng ở 3 nơi): mỗi lệnh có `ToFingerprint()` trả bản dữ liệu đã chuẩn hoá; `IdempotencyCheck.Compare(saved, incoming)` trả `New`, `Replay` hoặc `Conflict`. Đặt ở `AppManagers.Shared/Common`. Lưu tạm và thanh toán **không** dùng vì luật khác (bảng chống trùng ở mục 2).
6. **Options pattern:** cấu hình (chuỗi kết nối, địa chỉ Caddy được tin, thời hạn phiên) đọc qua `IOptions<T>` có `ValidateOnStart`. Thiếu hay sai thì app không khởi động, thay vì lỗi lúc đang bán.
7. **Nhóm endpoint:** `MapGroup` cho mỗi phân hệ, gắn policy ở nhóm, nên không quên quyền ở từng endpoint. Kiểm tra hình thức dùng validation có sẵn của Minimal API trong .NET 10 (`AddValidation()`), không thêm FluentValidation.
8. **Test Data Builder:** `OrderBuilder`, `ProductBuilder`... ở project test, giá trị mặc định hợp lệ, test chỉ ghi phần mình quan tâm. Ví dụ 6.2 vẫn đọc từ `shared-test-cases/`.

**React**

9. **Union cho trạng thái màn hình:** `ScreenState` gồm tải, trống, lỗi, mất mạng, không có quyền, có dữ liệu; `switch` có kiểm tra `never` nên thiếu trạng thái là lỗi biên dịch. Một component `ScreenStateView` hiện các trạng thái chung (mục 8).
10. **Reducer cho đơn đang nhập:** hành động là union có tên (`ADD_LINE`, `SET_DISCOUNT`...), reducer là hàm thuần, test không cần giao diện.
11. **Lỗi API có kiểu:** `httpClient` đổi ProblemDetails thành `ApiError` có `code`; câu tiếng Việt cho người dùng lấy từ một bảng `errorMessages.ts`.
12. **Khoá truy vấn ở một chỗ:** mỗi feature một `queryKeys.ts` (`salesKeys.orders(date)`), để sau khi ghi làm mới đúng dữ liệu.

**Không dùng** (xem thêm mục 9): MediatR và pipeline behavior, AutoMapper, `IRepository<T>`, Specification, sự kiện cho tiền, nợ, quỹ, kho. Không mở transaction tự động bằng endpoint filter hay decorator, vì thứ tự khoá phải nằm trong use case và đọc thấy được. Không dùng lớp handler cơ sở chung.

## 2. Transaction

**`IUnitOfWork`** có đúng hai hàm:

- `RunInTransactionAsync`: mở transaction, chạy use case, lưu lần cuối, commit. Gọi lồng nhau thì báo lỗi.
- `SaveChangesAsync`: lấy id giữa chừng cho giao dịch quỹ, biến động kho, nhật ký. **Chưa commit.**

Chỉ use case ngoài cùng gọi `RunInTransactionAsync`. "Huỷ và tạo lại" là một handler, không gọi hai handler. Mức cô lập Read Committed, khoá trước rồi mới nạp entity.

**Thứ tự khoá**, giữ thứ tự đơn → khách → sản phẩm ở 16.2. Mỗi use case chỉ lấy các bậc mình cần, không đi ngược:

1. Mã chống trùng (`pg_advisory_xact_lock`). Với đơn hàng là `ClientOrderId`, vì đơn mới chưa có dòng để khoá.
2. `PendingOrder`.
3. Đơn, theo id.
4. Phiếu: phiếu thu nợ, phiếu kho, rồi phiếu quỹ; mỗi loại theo id.
5. Khách.
6. Sản phẩm, theo id.
7. Người dùng, theo id. Chỉ đăng nhập và quản lý người dùng cần.
8. Bộ đếm mã: mọi mã của một transaction cấp trong một lần gọi `ICodeGenerator`, theo thứ tự loại mã cố định.

- Lưu tạm, thanh toán, nhận đơn ngoại tuyến và xử lý đơn vướng đều lấy khoá 1. Xử lý đơn vướng dùng `ClientOrderId` **gốc** của đơn chờ.
- Cùng `PaymentAttemptId` nhưng khác `ClientOrderId` là lỗi phía app: ràng buộc không trùng chặn, trả mã lỗi rõ.
- Đăng nhập khoá dòng người dùng khi đếm số lần sai.
- **Kiểu khoá:** đơn dùng `FOR UPDATE` theo 16.2. Phiếu, khách, sản phẩm, người dùng dùng `FOR NO KEY UPDATE`, để không chặn việc kiểm tra khoá ngoại khi máy khác ghi dòng hàng hay nhật ký.
- **Huỷ phiếu:** khoá xong mới đọc trạng thái. Phiếu đã huỷ thì trả trạng thái hiện tại, không ghi thêm.
  - Phiếu thu nợ: đọc id đơn được phân bổ → khoá các đơn → khoá phiếu → khoá khách, để không chạy đua với huỷ hoá đơn (6.5, quy tắc 4).
  - Phiếu nhập: khoá phiếu kho → phiếu chi đi kèm → sản phẩm.
  - Chuyển quỹ: khoá cả hai đầu theo id.
- **Khoá người dùng:** khoá dòng của mọi chủ tiệm đang hoạt động và người bị khoá trong **một câu lệnh, theo id**, rồi mới đếm. Nhờ vậy luôn còn ít nhất một chủ tiệm (mục 2.1).

**Chống trùng.** Use case nào cũng khoá mã trước, rồi tìm bản đã ghi. Cách xử lý khi tìm thấy khác nhau:

| Việc | Đã có bản ghi cùng mã |
|---|---|
| Thanh toán | Theo 7 bước mục 4.3, dùng `PaymentAttemptId` |
| Lưu tạm | `ClientOrderId` giữ suốt đời đơn nên **không** mặc nhiên là gửi lại. Đơn không còn lưu tạm: từ chối, báo trạng thái mới. Nội dung giống hệt: coi là thành công. Khác nội dung: đúng phiên bản thì lưu và tăng phiên bản, sai thì từ chối |
| Thu nợ, phiếu kho, phiếu quỹ | Nội dung giống hệt: trả kết quả cũ (NT19). **Khác nội dung: từ chối (`Conflict`), trả mã phiếu đã ghi để app cho xem phiếu đó.** Người dùng chốt 04/12/2026 |

- "Giống hệt" là so dữ liệu người dùng gửi lên với dữ liệu đã lưu, sau khi chuẩn hoá (cắt khoảng trắng, số lẻ). Không so phần máy chủ tự tính như mã phiếu, giờ, tồn sổ. Thu nợ không so cách chia khi app tự chia; muốn phân biệt "tự chia" với "chọn hoá đơn" thì chốt cột lưu trước bước 3.
- Sau khi bị từ chối vì khác nội dung, app chỉ sinh mã mới khi người dùng chủ động tạo phiếu khác.
- Ràng buộc không trùng ở PostgreSQL là lớp cuối. Hai dòng của một lần chuyển quỹ cùng mã, nên ràng buộc là (mã, chiều).

**Chạy lại:** `UnitOfWork` chỉ chạy lại khi deadlock (`40P01`), có giới hạn, xoá ChangeTracker trước mỗi lần. Phải dò `InnerException` vì EF Core có thể bọc lỗi. Không bật `EnableRetryOnFailure`. Vi phạm ràng buộc đã biết (trùng tên thư mục, tên đăng nhập) đổi thành `BusinessRuleException` loại `Conflict`; ràng buộc lạ để 500.

**Thanh toán** tách ba phần:

| Phần | Lớp | Việc |
|---|---|---|
| `CheckoutPolicy` | `Domain` | Bước 1–6 mục 4.3, trả `Proceed`, `Replay` hoặc `Reject` |
| `InvoiceCalculator` | `Domain` | Tính lại tiền, trả `InvoiceDraft` hoặc lý do: lệch tiền, quỹ hay hình thức ngừng dùng, giờ bán sai |
| `InvoiceWriter` | `Application` | Cấp mã, ghi hoá đơn, phiếu thu, số nợ, kho, nhật ký. Không từ chối nghiệp vụ |

Khung rút gọn:

```csharp
public Task<CheckoutResult> HandleAsync(CheckoutCommand command, CancellationToken ct) =>
    unitOfWork.RunInTransactionAsync(async token =>
    {
        await locks.LockIdempotencyKeyAsync(command.ClientOrderId, token);
        await locks.LockPendingOrderAsync(command.PaymentAttemptId, token);
        await locks.LockOrderAsync(command.ClientOrderId, token);
        if (command.HasDebt)
            await locks.LockCustomerAsync(command.CustomerId, token);

        var state = await checkoutStates.LoadAsync(command, token); // đơn chờ, đơn, khách

        // Mục 4.3, bước 1–6
        var decision = CheckoutPolicy.Decide(state, command.ToAttempt(), actor);
        if (decision.IsReplay)
            return await checkoutResults.LoadAsync(decision, token);
        decision.ThrowIfRejected();

        // Mục 4.3, bước 7
        var productIds = state.CollectProductIds(command);
        await locks.LockProductsAsync(productIds, token);
        var pricing = await checkoutStates.LoadPricingAsync(productIds, command, token); // sản phẩm, quỹ, hình thức

        var draft = InvoiceCalculator.Calculate(state, pricing, command.ToAttempt(), timeProvider.GetUtcNow());
        draft.ThrowIfRejected();
        return await invoiceWriter.WriteAsync(draft, token);
    }, ct);
```

- `ReceiveOfflineOrderHandler` dùng lại cả ba phần, nhưng đổi lý do từ chối thành `PendingOrder` theo mục 4.10 thay vì ném lỗi.
- Không tìm thấy khách là lỗi riêng, xét **sau** bước 1–5 để không chặn gửi lại.
- Số nợ điện thoại gửi phải bằng số nợ tính lại, lệch thì từ chối. Nếu không, thu ngân có thể khai nợ 0 để qua bước 6 (NT17).
- `actor` gồm người bán và người gửi, vì gửi hộ có hai người khác nhau.
- Giá lấy theo quy tắc 11 mục 6.1, không lấy lại giá hiện tại của sản phẩm.

**Thu nợ:** khoá mã chống trùng → đọc id đơn còn nợ → khoá đơn theo id → khoá khách → đọc lại số nợ → chia. Số nợ đã đổi thì xử lý như M22.

## 3. API và quyền

- Minimal API; mỗi phân hệ một file `...Endpoints.cs`: của CarWash ở `CarWash.Api`, của `Auth`, `Settings` ở `AppManagers.Host`.
- Các API của CarWash giữ như thiết kế trước, chỉ thêm tiền tố `/api/car-wash`, khai ở **một chỗ** trong `MapCarWashEndpoints()`. Phần chung không có tiền tố này: `/api/auth`, `/api/users`, `/api/settings`, `/api/audit-logs` (chỉ chủ tiệm, chỉ đọc), `/api/health`.
- Quyền theo vai trò ở `Api` và `Host`; quyền theo dữ liệu (hoá đơn hôm nay, khách được nợ) ở `Application`.
- Mặc định bắt buộc đăng nhập (`FallbackPolicy`); phần riêng dùng policy `Owner`. Một test so toàn bộ endpoint với bảng 2.2.
- Xác thực: handler nhỏ đọc cookie, bảng `user_sessions` chỉ lưu SHA-256; mật khẩu dùng `PasswordHasher` có sẵn, đặt sau interface vì `Shared` không có gói Identity. Yêu cầu ghi phải kiểm tra `Origin`. App chạy sau Caddy nên cấu hình `ForwardedHeaders` và chỉ tin địa chỉ của Caddy, để so đúng địa chỉ gốc.
- `/api/car-wash/sales/catalog` không có giá vốn; `/api/car-wash/products` chỉ cho chủ tiệm. API đơn hàng không có giá vốn cho cả hai vai trò. Một test quét JSON mọi endpoint bằng phiên thu ngân (NT20).
- Lỗi theo ProblemDetails, có trường `code` ổn định. `Kind` đổi sang 400, 403, 404, 409 ở **một chỗ**.
- Thanh toán bị từ chối chỉ ghi log kỹ thuật, không có thông tin khách.
- API chỉ thêm trường, không phá bản app liền trước.

## 4. Đặt tên

Code, thư mục, bảng, cột và giá trị enum dùng **tiếng Anh**; tiếng Việt để giải thích và hiện trên giao diện. Bảng từ vựng ở [.claude/glossary.md](../.claude/glossary.md).

| Nơi | Quy tắc | Ví dụ |
|---|---|---|
| C# | PascalCase | `Order.PaymentAttemptId` |
| Bảng, cột | snake_case, bảng số nhiều | `orders.payment_attempt_id` |
| API | gạch nối, số nhiều | `/api/car-wash/orders/{id}/cancel` |
| JSON, TypeScript | camelCase | `paymentAttemptId` |
| Enum trong DB, JSON | CHỮ_HOA | `DRAFT` |
| React | PascalCase; hook có `use` | `CheckoutPage.tsx`, `useSyncQueue` |

JSON: tiền là số nguyên; số lượng và phần trăm là chuỗi (`"5.5"`) để không qua số thực.

## 5. Frontend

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
│  ├─ shared/            # httpClient, UI chung, định dạng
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
- ESLint chặn import sai chiều, cả đường tương đối và alias; mỗi luật có một ca thử import sai. `no-restricted-imports` ở khối cấu hình sau ghi đè khối trước; khó bảo trì thì dùng `eslint-plugin-boundaries` (tra giấy phép).
- Dữ liệu máy chủ: TanStack Query, chỉ trong bộ nhớ. Đơn đang nhập: reducer và IndexedDB.
- Giai đoạn 2 đã cần service worker lưu vỏ app và đơn đang nhập (F38). Hàng chờ bán ngoại tuyến ở giai đoạn 4.
- Service worker không lưu `/api/*`; bản mới không tự thay khi đang bán.
- Hàng chờ ghi xuống máy trước khi gửi, chỉ gỡ khi máy chủ xác nhận, chỉ một tab gửi.

## 6. Thư viện

Giấy phép ghi theo hiểu biết, **phải tra lại khi cài**. Gói Microsoft, EF Core, Npgsql ghim 10.0.x.

| Phần | Gói |
|---|---|
| Backend | Npgsql.EntityFrameworkCore.PostgreSQL (PostgreSQL), EF Core Design (MIT), Microsoft.Extensions.Identity.Core cho `PasswordHasher` (MIT), BannedApiAnalyzers (MIT). `Domain` không có gói chạy nào |
| Test C# | xunit.v3 (Apache-2.0), Mvc.Testing (MIT), Testcontainers.PostgreSql (MIT), ArchUnitNET (cần tra) |
| Frontend | react, react-router, @tanstack/react-query (MIT); giai đoạn 2: idb (ISC), vite-plugin-pwa (MIT) |
| Test, build | Vite, Vitest, Testing Library, jsdom, ESLint (MIT), TypeScript, Playwright, fake-indexeddb (Apache-2.0) |
| HTTPS | Caddy trong container (Apache-2.0) |

Chưa xác minh: vite-plugin-pwa với bản Vite sẽ dùng; `dotnet test` với xUnit v3; Testcontainers trên máy này; điều khoản Docker Desktop; bộ nhớ trên VPS 2 GB.

## 7. Migration và dữ liệu thật

- Migration chạy bằng lệnh riêng (`migrate`), không tự chạy khi mở app. Bộ thật: ngoài giờ bán, sao lưu trước.
- Tạo migration bằng một script trong repo, luôn chỉ định `--project AppManagers.Infrastructure --startup-project AppManagers.Host`. Test kiểm tra model khớp snapshot và có đủ 21 bảng.
- Sao lưu liên tục (WAL, mục 16.5): chọn pgBackRest hoặc WAL-G và chốt image PostgreSQL có công cụ đó trước giai đoạn 5. Cấu hình để ở `deploy/`, khoá để ngoài repo.
- Lệnh `init` (dữ liệu 9.5, chủ tiệm đầu tiên; chỉ khi DB trống) và `reset-password`.

| | Thử | Thật |
|---|---|---|
| Nơi đặt | Trong repo | Thư mục riêng ngoài repo |
| Tên Compose, DB | `app-managers-dev`, `app_managers_dev` | `app-managers-prod`, `app_managers_prod` |
| Cổng PostgreSQL | `127.0.0.1:54321` | Không mở |
| HTTPS | 8443 | 443 |
| Volume | Thường | `external: true` để `down -v` không xoá |

Test C# tự tạo container riêng, không đọc chuỗi kết nối của máy. Playwright dùng DB `app_managers_e2e`.

## 8. Các bước giai đoạn 1

| Bước | Làm | Kiểm tra |
|---|---|---|
| 1 | `.gitignore`, `.dockerignore`, 7 project ở mục 1, `UnitTests`, analyzer, React trống, ESLint, Prettier, `/api/health` | Build, test, lint qua; cố ý tham chiếu sai, kể cả bắc cầu, thì báo lỗi |
| 2 | Bật Docker. Dockerfile, Compose bộ thử, Caddy, `IntegrationTests` với Testcontainers | Mở được qua HTTPS; API sai đường dẫn trả 404 JSON; app sau Caddy nhận đúng địa chỉ gốc; múi giờ Việt Nam đúng trong container |
| 3 | Bổ sung đủ tên cột vào từ vựng; 21 bảng, migration đầu, `migrate`, test ranh giới module và phân hệ | Test tên bảng, cột theo từ vựng; script migration chạy từ `Host`, model khớp snapshot; ràng buộc theo 9.3; `database-reviewer` |
| 4 | `UnitOfWork`, `RowLocks`, `CodeGenerator`, `AuditLogger`, `VietnamClock`, `DiacriticsRemover`, `init` | Cấp mã song song không trùng; deadlock thì chạy lại; khoá mã chống trùng chặn được hai lần ghi song song; biên 00:00 |
| 5 | Vỏ React: khung menu theo vai trò, gọi API và xử lý lỗi chung, các trạng thái chung | 360 px, chữ 130%; đủ trạng thái lỗi và mất mạng |
| 6 | Đăng nhập, phiên, quyền, M01, `reset-password` | TC F01; sai 5 lần, cả khi gửi song song; `Origin` lạ bị chặn; `security-auditor` |
| 7 | Cài đặt, người dùng, màn xem nhật ký (M20) | TC F37, F36; hai chủ tiệm khoá nhau song song vẫn còn một người; thu ngân không xem được nhật ký |
| 8 | Thư mục 2 cấp (M10) | F03, F04, F39 |
| 9 | `MoneyRounding`, giá sau giảm (C# và React), sản phẩm (M11) gồm F05, F06, F07, F08; ảnh sản phẩm (P3) hoãn | Tạo đủ thư mục và sản phẩm mẫu; thu ngân gọi thẳng API bị chặn |
| 10 | Rà giai đoạn | Điện thoại thật qua HTTPS; các agent rà soát |

Lệnh quản trị ở `AppManagers.Host/Commands`. Chỉ `migrate` chạm `Infrastructure`; `init` và `reset-password` gọi use case để kết thúc phiên và ghi nhật ký.

Đầu giai đoạn 2, thử với PostgreSQL thật trước khi làm màn hình: hai lần thanh toán cùng một đơn mới; Lưu tạm song song Hoàn tất, với dòng hàng ngược thứ tự id; Lưu tạm lần hai có sửa không bị mất.

Đầu giai đoạn 3, thử tương tự: hai lần huỷ cùng một phiếu nhập chỉ trừ kho một lần; huỷ phiếu thu nợ song song huỷ hoá đơn; cùng mã chống trùng nhưng khác số tiền thì bị từ chối.

## 9. Đã loại

| Phương án | Xem lại khi |
|---|---|
| Một project, hoặc hai project `Domain` và `Api` | Người dùng đổi ý vì Clean Architecture tốn công hơn lợi ích |
| `IRepository<T>` chung, MediatR, AutoMapper | Không dự kiến |
| Table splitting `Product` và `StockItem` | Có nhiều kho; lúc đó tách bảng tồn thật |
| Phân hệ `OfflineSync` ở backend | Có thêm nguồn đơn khác, như bán online |
| Chạy lại theo tên ràng buộc chống trùng | Advisory lock gây chờ đáng kể khi đo |
| `Application` dùng thẳng `DbContext` | Interface truy vấn tăng quá nhiều, gây chậm việc |
| Modular slices, mỗi module một `DbContext` | Tài liệu bỏ yêu cầu một transaction |
| Mỗi phân hệ một project | Có nhiều nhóm cùng lập trình, hoặc cần bán kèm/không kèm phân hệ |
| CarWash mỏng, `Sales`, `Cashbook`, `Inventory` là phần chung ngay từ đầu (khuyến nghị, người dùng không chọn 04/12/2026) | Làm mảng thứ hai |
| Nạp plugin lúc chạy, microservices | Có số đo hoặc nhu cầu bên thứ ba viết module |
| Tự migration khi mở app | Có sao lưu tự động bắt buộc trước cập nhật |
| ASP.NET Identity đầy đủ | Cần 2FA hoặc đăng nhập ngoài |
| Id có kiểu riêng (`OrderId`, `ProductId`) | Gặp lỗi truyền nhầm id, nhất là ở hàm khoá; hiện tốn converter cho 21 bảng |
| Transaction tự động qua endpoint filter, decorator | Không dự kiến: thứ tự khoá phải nằm trong use case |
| Mẫu State mỗi trạng thái một lớp | Một entity có nhiều trạng thái và quy tắc khác nhau theo trạng thái |

## 10. Cần chốt

**Cấu trúc và kỹ thuật** (chốt xong ghi cấu trúc vào `CLAUDE.md`, không sửa mục 16)

- [x] K1. Clean Architecture: `Domain`, `Application`, `Infrastructure`, `Api` (người dùng chốt 03/12/2026)
- [x] K1a. Dự án `app-managers`, solution `AppManagers`; `CarWash` là module trọn gói có bộ 4 project riêng (người dùng chốt 04/12/2026)
- [ ] K1b. Chi tiết ở mục 1: thêm project `AppManagers.Infrastructure`, một `AppDbContext`, tiền tố `/api/car-wash`, hai project test, một entity `Product`, không có phân hệ `OfflineSync` ở backend, `Application` không có EF Core
- [x] K2. Code và thư mục đặt tên tiếng Anh (người dùng chốt 03/12/2026)
- [ ] K3. Minimal API
- [ ] K4. `IUnitOfWork`, thứ tự khoá 8 bậc, kiểu khoá, luật chống trùng theo từng việc, chỉ chạy lại khi deadlock (mục 2)
- [ ] K5. Số lượng, phần trăm là chuỗi trong JSON
- [ ] K6. Migration bằng lệnh riêng; bộ thật ngoài repo; Caddy
- [ ] K7. Danh sách thư viện
- [ ] K9. Các mảng ở mục 1.2 và 5 điểm giữ từ bản đầu
- [ ] K12. Mẫu thiết kế ở mục 1.4, nhất là 8 điểm thêm mới ở backend: value object `Money`, máy trạng thái, factory method, `FundLedger`, `IdempotencyCheck`, options, nhóm endpoint, test builder
- [x] K10. Cùng mã chống trùng nhưng khác nội dung thì từ chối và cho xem phiếu đã ghi (người dùng chốt 04/12/2026). Đã thêm vào tài liệu 1.9 thành N31
- [x] K11. Màn xem nhật ký làm ở bước 7 (người dùng chốt 04/12/2026)
- [x] K8. Bảng, cột và giá trị enum dùng tiếng Anh, theo quy tắc đặt tên của người dùng; áp dụng khi người dùng yêu cầu sửa hết các điểm rà soát (04/12/2026). Còn đổi được đến trước migration đầu tiên

**Điểm nghiệp vụ ghi nhận khi đọc tài liệu**

Không thuộc thiết kế source base và không phải việc sửa tài liệu. Hỏi lại khi làm tới bước ghi ở cột cuối.

| # | Vấn đề | Khuyến nghị | Cần trước |
|---|---|---|---|
| T1 | Giai đoạn 0 chưa xong (chủ tiệm chưa duyệt giao diện, N30) | Làm nền tảng song song; giai đoạn 1 không phụ thuộc M03–M06 | Bước 1 |
| T2 | Chưa nói ai tạo chủ tiệm đầu tiên | Lệnh `init` trên máy chủ | Bước 4 |
| T13 | Thu ngân gửi lại thanh toán sang hôm sau: 4.3 trả hoá đơn cũ, 2.2 không cho xem hoá đơn ngày khác | Chỉ trả mã HD, trạng thái, số tiền cho đúng người bán | Giai đoạn 2 |
| T3 | `nhat_ky.nguoi_dung_id` bắt buộc, nhưng lệnh của admin không có người dùng | Cho phép trống khi do admin hoặc hệ thống; khác 9.3 nên phải hỏi | Bước 3 |
| T4 | M01 báo riêng "đã bị khoá", có thể lộ tên đăng nhập có thật (trái F01) | Chỉ báo khi mật khẩu đúng | Bước 6 |
| T5 | M11 bật theo dõi kho thì mở M24, nhưng M24 ở giai đoạn 3 | Ẩn công tắc đến giai đoạn 3 | Bước 9 |
| T6 | Người khác đăng nhập cùng máy thì phiên cũ ra sao | Kết thúc phiên cũ, không xoá đơn trên máy | Bước 6 |
| T7 | Giá đơn trực tuyến: quy tắc 11 mục 6.1 đã lấy giá lúc thêm vào đơn; chưa nói có ghi nhật ký khi khác giá hiện tại | Ghi nhật ký như đơn ngoại tuyến | Giai đoạn 2 |
| T8 | Cột "Xong khi" giai đoạn 2 thiếu nhiều TC | Ghi "mọi TC của F trong giai đoạn" | Giai đoạn 2 |
| T9 | Làm tròn số âm: 6.1 và 16.2 có thể hiểu khác nhau | Theo 16.2, ghi rõ ở 6.1 | Giai đoạn 3 |
| T10 | 4.10 quy tắc 5: "ở tương lai", "cũ hơn 7 ngày" so với mốc nào, khi "không so với thời điểm đồng bộ" | Hỏi, không tự đặt | Giai đoạn 4 |
| T11 | 4.3 nói từ chối, 4.10 nói đơn ngoại tuyến vào Chờ xử lý | Ghi rõ ở 4.3: đơn ngoại tuyến theo 4.10 | Giai đoạn 4 |
| T12 | Lệnh xoá dữ liệu thử không có cách tự chặn khi đã dùng thật | Bắt gõ tên DB và có bản sao lưu mới | Giai đoạn 5 |

**Máy lập trình:** .NET SDK 10.0.404, Node 22.14.0, npm 10.9.2. Docker Desktop **không chạy** lúc kiểm tra; cần bật trước bước 2.

## 11. Đã sửa so với bản của agent

- Agent đề xuất một project; người dùng chọn Clean Architecture. Ngày 04/12/2026 đã sửa theo 20 điểm rà soát.
- Agent để phần tính tiền sang giai đoạn 2. Nhưng M11 có "Giá sau giảm" theo %, nên làm tròn và giá sau giảm phải có ở giai đoạn 1.
- Agent coi giá đơn trực tuyến là chưa có quy tắc. Quy tắc 11 mục 6.1 đã có, chỉ còn phần nhật ký.
