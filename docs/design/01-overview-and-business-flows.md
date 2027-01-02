# Phần 1: Tổng quan và nghiệp vụ (mục 1–4)

[Mục lục](README.md) · Phần sau: [Yêu cầu và tính toán](02-requirements-and-calculations.md)

---

## 1. Tổng quan, mục tiêu, phạm vi và các quyết định

### 1.1 App dùng để làm gì

App giúp tiệm rửa xe tạo đơn, thu tiền, theo dõi quỹ và xem doanh thu. Tiệm bán cả **dịch vụ** (rửa xe, vá vỏ...) và **hàng hoá** (nhớt, nước kính, phụ tùng...). Trong tài liệu, cả hai gọi chung là **hàng hoá/dịch vụ**.

App là **web app**: mở bằng trình duyệt, dùng chung cho điện thoại và máy tính, cài được biểu tượng ra màn hình chính như app thường.

**Vì sao làm app riêng:** chủ tiệm cần app gọn hơn phần mềm bán hàng phổ thông nên làm app riêng (X12).

### 1.2 Mục tiêu

| # | Mục tiêu | Cách nhận biết đạt |
|---|---|---|
| 1 | Tạo đơn và thu tiền nhanh | Đơn 1 dịch vụ, trả đủ tiền mặt: không quá 5 lần chạm từ lúc bấm Tạo đơn |
| 2 | Tự quản lý danh mục, hàng hoá/dịch vụ và giá | Chủ tiệm tự làm, không cần lập trình viên |
| 3 | Biết trong ngày có đơn nào, doanh thu và quỹ bao nhiêu | Xem được trên điện thoại, số liệu cập nhật ngay sau khi thu tiền |
| 4 | Xem doanh thu từ danh mục → hàng hoá → hoá đơn | Tổng các cấp khớp nhau |

Nguyên tắc thiết kế: ít bước, chữ và nút đủ lớn để dùng khi đang làm việc, không đưa vào tính năng không cần.

### 1.3 Từ dùng trong tài liệu

| Từ | Nghĩa |
|---|---|
| Danh mục | Nhóm hàng hoá/dịch vụ, ví dụ Rửa xe, Nhớt |
| Đơn hàng | Một lần bán cho khách, ở bất kỳ trạng thái nào |
| Đơn lưu tạm | Đơn hàng chưa thu tiền, ví dụ xe đang rửa |
| Hoá đơn | Đơn hàng **đã hoàn tất**: khách trả đủ, hoặc còn nợ một phần hay toàn bộ. Đây không phải hoá đơn điện tử hay hoá đơn thuế |
| Công nợ | Số tiền khách còn nợ tiệm |
| Giá vốn | Số tiền tiệm bỏ ra để có hàng đã bán |
| Lợi nhuận gộp | Doanh thu thuần trừ giá vốn; chưa trừ điện, nước, lương |
| Quỹ | Nơi giữ tiền: quỹ tiền mặt hoặc một tài khoản |
| Phiếu thu, phiếu chi | Một lần tiền vào hoặc ra khỏi quỹ |
| Giá trị niêm yết | Tiền hàng theo giá gốc, chưa giảm |
| Doanh thu thuần | Tiền hàng sau mọi khoản giảm giá |

### 1.4 Nhãn nguồn

| Nhãn | Ý nghĩa |
|---|---|
| `[YC]` | Chủ tiệm yêu cầu trực tiếp |
| `[ĐX]` | Đề xuất thêm. Nhãn được giữ lại kể cả khi đã đồng ý làm theo, để biết chỗ nào có thể đổi |

### 1.5 Thông tin chung

| Mục | Giá trị |
|---|---|
| Tên tiệm | Nhập ở Cài đặt, không cần sửa app |
| Thiết bị | Điện thoại để bán hàng; máy tính để xem, in và xuất báo cáo |
| Số chi nhánh | 1, không hiện bộ lọc chi nhánh |
| Người dùng | Cấp cao nhất, chủ tiệm, thu ngân, quản lý khu (mục 2.1) |
| Ngôn ngữ, tiền tệ | Tiếng Việt; VNĐ, không có số lẻ dưới 1 đồng |
| Ngày | Giờ Việt Nam, từ 00:00 đến 23:59 |
| Màu | Xanh dương, nền sáng |
| Công nghệ | Backend C#, frontend React; chi tiết ở [mục 16](06-technology-and-deployment.md#16-công-nghệ-và-triển-khai) |
| Máy chủ | Ban đầu chạy ở máy tính cá nhân, sau đó lên cloud hoặc VPS; admin vận hành |
| Ngân sách | Dưới 3.000.000đ/năm nếu thuê cloud ([mục 16.7](06-technology-and-deployment.md#167-ngân-sách-vận-hành)) |

### 1.6 Các quyết định

**Hai mức chắc chắn:**

- **Đã trả lời:** chủ tiệm trả lời trực tiếp.
- **Theo đề xuất:** được đồng ý làm theo giá trị đề xuất, có thể sửa sau. Chưa nên coi là quyết định cuối cùng.

| # | Nội dung | Quyết định | Mức |
|---|---|---|---|
| A1 | Phạm vi quỹ và cà phê | Quỹ **chỉ tính cho rửa xe**, không tính cà phê. Sau này có thể làm thêm app quản lý cà phê hoặc bán thiết bị gia dụng; hiện tại không làm | Đã trả lời |
| A2 | Nước kính | Là **một loại hàng hoá bán** | Đã trả lời |
| A3 | Phụ thu | Là việc sửa thêm hoặc làm thêm theo yêu cầu của khách; tính tiền **như một hàng hoá** | Đã trả lời |
| A4 | Dữ liệu cũ | Chỉ nhập **số dư quỹ ban đầu**. Chuyển dữ liệu cũ từ Excel hoặc hoá đơn: có thể làm sau | Đã trả lời |
| Q1 | "Tự tạo được" là gì | Tự tạo cả hình thức thanh toán và tài khoản | Theo đề xuất |
| Q2 | Trả một phần tiền mặt, một phần chuyển khoản | Có | Theo đề xuất |
| Q3 | Bán cà phê, nước uống | Không, theo A1 | Đã trả lời |
| Q4 | Danh mục con | **Có**. `[ĐX]` Tối đa 2 cấp | Đã trả lời; chi tiết theo đề xuất |
| Q5 | Sơ đồ khoang rửa | Không; dùng danh sách đơn đang chờ | Theo đề xuất |
| Q6 | Biển số, tên, số điện thoại khách | Có ô nhập, không bắt buộc; trống thì ghi "Khách lẻ" | Theo đề xuất |
| Q7 | Khách nợ | **Có** (mục 4.8) | Đã trả lời; chi tiết theo đề xuất |
| Q8 | Tồn kho, giá vốn | **Có** (mục 4.9) | Đã trả lời; chi tiết theo đề xuất |
| Q9 | Trả hàng từng phần | Không; huỷ cả đơn và tạo lại | Đã trả lời |
| Q10 | Thu, chi ngoài đơn hàng | Có | Đã trả lời |
| Q11 | Quyền thu ngân | Xem mục 2 | Theo đề xuất |
| Q12 | In hoá đơn, mã QR | Chưa có ở bản đầu | Theo đề xuất |
| Q13 | Dùng khi mất mạng | Chủ tiệm yêu cầu tìm giải pháp. `[ĐX]` Bán được khi mất kết nối, tự đồng bộ sau (mục 4.10) | Đã trả lời; cách làm: theo đề xuất |
| Q14 | Hoá đơn điện tử, thuế | Ngoài phạm vi; chủ tiệm tự xác nhận nghĩa vụ thuế | Theo đề xuất |
| X2 | Công nghệ và máy chủ | C#, React; admin vận hành; ban đầu máy cá nhân, sau đó cloud hoặc VPS ([mục 16](06-technology-and-deployment.md#16-công-nghệ-và-triển-khai)). Ngân sách dưới 3.000.000đ/năm nếu thuê cloud | Đã trả lời |
| X12 | Làm app riêng hay dùng phần mềm có sẵn | Làm app riêng | Đã trả lời |
| X13 | Sao lưu | Dày hơn mỗi ngày: 2 giờ một lần, hoặc giải pháp tốt hơn. `[ĐX]` Chọn sao lưu liên tục, mất tối đa 5 phút; 2 giờ là mức tối thiểu (mục 11.4) | Đã trả lời; cách làm: theo đề xuất |
| N9 | Huỷ và tạo lại | Có, chỉ chủ tiệm; doanh thu tính vào ngày thanh toán lại (mục 4.4) | Đã trả lời |
| X14 | Bán thật ở đâu | Bán thật ngay trên máy tính cá nhân, lên VPS hoặc cloud sau (mục 16.3) | Đã trả lời |
| X3, X15, X16, X17 | Khôi phục mật khẩu chủ tiệm; cơ sở dữ liệu; nợ cũ của khách; nợ nhà cung cấp | Qua admin; PostgreSQL 17; không nhập nợ cũ; không theo dõi nợ nhà cung cấp | Chủ tiệm đồng ý theo đề xuất |
| N8, N10–N19 | Các đề xuất ở mục 15.3 | Làm như đề xuất | Chủ tiệm đồng ý theo đề xuất |
| N23 | Tên miền, VPS | Chạy được ở máy tại tiệm hoặc VPS (mục 16.3, 16.4) | Đã trả lời |
| N20–N22 | Bán khi mất mạng | App **tự lưu trên máy**, có mạng thì **tự cập nhật**. Cúp điện thì ghi giấy, sau đó nhập tay vào app (mục 4.10) | Đã trả lời; chi tiết theo đề xuất |
| N24–N29 | Các đề xuất ở mục 15.3 | Làm như đề xuất, cùng nguyên tắc tự lưu và tự cập nhật | Đã trả lời; chi tiết theo đề xuất |

**14 quy tắc bổ sung B1–B14** (tất cả: theo đề xuất `[ĐX]`):

| # | Quy tắc |
|---|---|
| B1 | Bấm + là thêm ngay vào đơn; dòng hàng hiện luôn ô giảm giá, chạm để sửa |
| B2 | Hình thức loại tiền mặt vào quỹ tiền mặt; loại chuyển khoản được chọn tài khoản, có sẵn mặc định |
| B3 | Chỉ chủ tiệm thấy nút quản lý danh mục và thêm hàng hoá trong màn tạo đơn |
| B4 | Thu ngân luôn thấy mọi đơn lưu tạm, kể cả của ngày trước |
| B5 | Thu ngân thấy tổng doanh thu hôm nay; không thấy Tuần này, Tháng này |
| B6 | Hoá đơn tính theo lúc hoàn tất, kể cả còn nợ; đơn lưu tạm ở tab riêng, không cộng vào tổng |
| B7 | Lọc theo hình thức thanh toán: đơn trả kết hợp vẫn hiện, ghi rõ phần tiền của hình thức đang lọc |
| B8 | Đổi tên danh mục/hàng hoá: báo cáo gộp theo mã, hiện tên ở lần bán cuối trong kỳ |
| B9 | Đơn lưu tạm giữ giá lúc thêm hàng hoá vào đơn |
| B10 | Nhập giá mới thì giá mới là chuẩn; phần trăm chỉ để hiển thị |
| B11 | Đơn 0đ vẫn hoàn tất được, không tạo phiếu thu |
| B12 | Phiếu thu/chi nhập sai thì huỷ kèm lý do; cấp cao nhất và Quản trị xoá được (mục 4.12) |
| B13 | Quỹ được phép âm, có cảnh báo |
| B14 | Danh sách hoá đơn ở báo cáo cấp 3 xếp mới nhất trước |

### 1.7 Cách áp dụng quyết định A1–A3

1. **A1 → tiền rửa xe cần để riêng.** App chỉ biết tiền rửa xe. Nếu dùng chung két hoặc tài khoản ngân hàng với cà phê, số dư trong app sẽ **không bằng** số tiền thực tế trong két hoặc tài khoản đó. Nên dùng két riêng và tài khoản riêng.
2. **A2 → "Nước kính" là hàng hoá, không phải danh mục.** 8 danh mục chủ tiệm đưa được giữ nguyên. `[ĐX]` Hàng hoá mẫu "Nước kính" tạm đặt trong danh mục **Nước mát**, bật số lượng lẻ. Chủ tiệm tự chuyển danh mục hoặc tạo danh mục riêng được.
3. **A3 → thêm công tắc "Nhập giá khi bán".** Tiền phụ thu mỗi lần một khác, còn hàng hoá thường có giá cố định. `[ĐX]` Hàng hoá bật công tắc này sẽ cho nhập giá ngay trong đơn, kèm nội dung công việc. Chi tiết ở F08.

### 1.8 Phạm vi

**Có ở bản đầu:** bán khi mất mạng, danh mục con, khách hàng và công nợ, tồn kho và giá vốn, đăng nhập và phân quyền, danh mục và hàng hoá, tạo đơn, thanh toán, danh sách đơn, sổ quỹ, báo cáo 3 cấp, xuất và in báo cáo, cài đặt, cấp cao nhất tải và nạp bản sao lưu.

**Module phòng trọ** `[YC]`: quản lý nhiều khu nhà trọ, mỗi khu sổ quỹ và báo cáo riêng. Tách rời hoàn toàn với rửa xe, chung một cơ sở dữ liệu nhưng bảng riêng. Chi tiết ở [mục 17](07-rental.md).

**Không có ở bản đầu:** cà phê, bán thiết bị gia dụng, chuyển dữ liệu cũ, nợ nhà cung cấp, định mức vật tư cho dịch vụ, nhiều chi nhánh rửa xe (nhiều khu trọ thuộc mục 17, không phải chi nhánh), bán online, vay vốn, chat AI, kế toán thuế, hoá đơn điện tử, tích điểm, trả hàng từng phần, sơ đồ khoang, in hoá đơn, mã QR.

**Chuẩn bị cho mở rộng** `[ĐX]`: dữ liệu có sẵn một trường "mảng kinh doanh", bản đầu luôn là Rửa xe và **không hiện trên màn hình** (mục 9.4). Nhờ vậy sau này thêm mảng khác thì quỹ và báo cáo vẫn tách riêng, không phải làm lại dữ liệu.

---

## 2. Người dùng và phân quyền `[ĐX]`

### 2.1 Người dùng

| Vai trò | Công việc | Thiết bị chính |
|---|---|---|
| Cấp cao nhất | **Đúng một** tài khoản. Toàn quyền rửa xe và mọi khu trọ; tạo mọi tài khoản, giao khu, bảo trì khu | Điện thoại và máy tính |
| Quản trị | `[YC]` Mọi quyền như cấp cao nhất, kể cả sao lưu và nhật ký; tạo được nhiều tài khoản | Điện thoại và máy tính |
| Chủ tiệm | Quản lý toàn bộ **tiệm rửa xe**; cũng có thể bán hàng; tạo tài khoản thu ngân. Không vào phòng trọ | Điện thoại và máy tính |
| Thu ngân | Tạo đơn, thu tiền. Không vào phòng trọ | Điện thoại |
| Quản lý khu | Toàn quyền **một** khu trọ được giao (mục 17.2). Không vào rửa xe | Điện thoại |

Mỗi người dùng một tài khoản riêng, một vai trò, để biết ai đã tạo hoặc huỷ đơn. Tài khoản rửa xe không thấy phòng trọ và ngược lại; riêng **chủ tiệm** có thể được cấp cao nhất giao thêm **một** khu trọ, khi đó thấy cả rửa xe và khu đó, với quyền như quản lý khu (mục 17.2). Thu ngân làm thêm việc trọ thì dùng tài khoản khác. Luôn phải còn ít nhất một chủ tiệm đang hoạt động.

`[YC]` Tài khoản **Quản trị**: ở mọi mục khác của tài liệu, "cấp cao nhất" hiểu là cả Quản trị, trừ:

- Tạo và quản lý trong app như tài khoản thường; chỉ cấp cao nhất hoặc Quản trị khác làm được. Chủ tiệm không thấy và không sửa được.
- Bản sao lưu nào cũng kèm tài khoản Quản trị, như cấp cao nhất.

`[YC]` Tài khoản cấp cao nhất:

- Tạo bằng lệnh trên máy chủ (mục 16.6), giống lần khởi tạo tiệm; đã có thì lệnh từ chối. Không khoá, không hạ vai trò được qua app.
- Quên mật khẩu: admin đặt lại bằng lệnh trên máy chủ (mục 16.6). Không có người thứ hai mở hộ.
- Tài khoản chủ tiệm đang có ở tiệm **giữ nguyên**, không đổi thành cấp cao nhất.
- Cấp cao nhất không tính vào quy tắc "còn ít nhất một chủ tiệm" `[ĐX]`.
- **Chỉ cấp cao nhất** tải và nạp bản sao lưu, cả hai phần hoặc riêng rửa xe, nhà trọ (mục 4.11, M26). Chủ tiệm, thu ngân, quản lý khu không thấy và bị máy chủ từ chối.
- `[ĐX]` Không đổi vai trò sang hoặc ra khỏi Cấp cao nhất, Quản lý khu. Cần thì khoá tài khoản cũ, tạo tài khoản mới.

`[ĐX]` (N34) Hai chủ tiệm cùng lúc khoá nhau, hoặc khoá cùng lúc với đổi vai trò: máy chủ xét **lần lượt**. Việc nào làm còn 0 chủ tiệm đang hoạt động thì bị từ chối. Vì sao: quy tắc trên chưa nói trường hợp làm cùng lúc; nếu hai máy cùng kiểm tra rồi cùng ghi thì có thể không còn ai quản lý được app.

### 2.2 Bảng phân quyền

Bảng dưới là phần **rửa xe**. Cấp cao nhất có mọi quyền của chủ tiệm, và thêm hai quyền mà chủ tiệm không có: tải, nạp bản sao lưu (mục 4.11) và xem nhật ký. Quản lý khu không có quyền nào ở rửa xe. Quyền phòng trọ ở mục 17.2.

| Việc | Chủ tiệm | Thu ngân |
|---|:---:|:---:|
| Tạo đơn, chỉnh giảm giá, nhập giá phụ thu, thu tiền | Có | Có |
| Xem, mở lại, sửa mọi đơn lưu tạm (kể cả ngày trước) | Có | Có |
| Huỷ đơn lưu tạm | Có | Có |
| Xem hoá đơn và tổng doanh thu hôm nay | Có | Có |
| Xem hoá đơn và doanh thu các ngày khác | Có | Không; trừ hoá đơn chính mình đã thu khi app gửi lại lần thanh toán sang ngày sau (mục 4.3, bước 2) |
| Xem đơn đã huỷ | Có | Chỉ hoá đơn **bán và huỷ trong hôm nay**, và đơn lưu tạm huỷ hôm nay |
| Huỷ hoá đơn, Huỷ và tạo lại | Có | Không |
| Xoá hoá đơn, đơn lưu tạm, khách đã có hoá đơn, mọi phiếu; khôi phục (F54) | Không. Chỉ cấp cao nhất và Quản trị | Không |
| Xem, thêm khách hàng; sửa tên, số điện thoại, biển số; xem số nợ của khách `[ĐX]` (N25) | Có | Có; ở hoá đơn nợ ngày trước chỉ thấy mã, ngày, số còn nợ |
| Bật "Cho phép nợ", ngừng dùng khách hàng | Có | Không |
| Ghi nợ khi bán | Có | Chỉ với khách đã được bật "Cho phép nợ" |
| Thu nợ | Có | Có |
| Huỷ phiếu thu nợ, xem báo cáo công nợ | Có | Không |
| Xem số tồn | Có | Có |
| Giá vốn, lợi nhuận, nhập hàng, kiểm kho | Có | Không |
| Bán khi mất mạng | Có | Có |
| Xử lý đơn đồng bộ bị vướng, gửi hộ đơn chờ của người khác (mục 4.10) | Có | Không |
| Thêm, sửa danh mục và hàng hoá | Có | Không |
| Xoá, khôi phục khách hàng, hàng hoá, danh mục, tài khoản, hình thức thanh toán, loại chi **chưa dùng lần nào** (F54) | Có | Không |
| Xoá, khôi phục các mục trên khi **đã dùng**; xoá tài khoản người dùng; Xoá hẳn trước hạn (F54) | Không. Chỉ cấp cao nhất và Quản trị | Không |
| Sổ quỹ, phiếu thu/chi, chuyển quỹ, loại chi, báo cáo khoản chi | Có | Không |
| Báo cáo, xuất và in báo cáo | Có | Không |
| Cài đặt tiệm, hình thức thanh toán, tài khoản | Có | Không |
| Người dùng: tạo, khoá, đặt lại mật khẩu | Chỉ tài khoản chủ tiệm và thu ngân; chỉ tạo mới được thu ngân. Không thấy cấp cao nhất và quản lý khu. Chỉ đặt lại mật khẩu cho thu ngân; đặt lại mật khẩu của chủ tiệm và đổi vai trò thì chỉ cấp cao nhất | Không |
| Nhật ký thao tác | Không. Chỉ cấp cao nhất xem được | Không |
| Đổi mật khẩu của chính mình, đăng xuất | Có | Có |

- Khi thanh toán, thu ngân thấy **tên** tài khoản nhận tiền để chọn, không thấy số dư.
- Quyền phải được kiểm tra ở **máy chủ** (máy tính chạy phần xử lý và lưu dữ liệu của app), không chỉ ẩn nút trên màn hình.

---

## 3. Sơ đồ chức năng và điều hướng

### 3.1 Sơ đồ chức năng

```mermaid
flowchart TD
    M01["M01 Đăng nhập"] --> M02["M02 Tổng quan"]
    M02 --> M03["M03 Chọn hàng hoá/dịch vụ"]
    M02 --> M08["M08 Danh sách đơn hàng"]
    M02 --> M12["M12 Sổ quỹ"]
    M02 --> THEM["Thêm"]

    M03 --> M04["M04 Giỏ hàng"]
    M04 --> M05["M05 Sửa dòng hàng"]
    M04 --> M06["M06 Thanh toán"]
    M06 --> M07["M07 Thanh toán thành công"]
    M03 -. "chỉ chủ tiệm" .-> M10
    M03 -. "chỉ chủ tiệm" .-> M11

    M08 --> M09["M09 Chi tiết đơn, huỷ đơn"]
    M08 -- "mở đơn lưu tạm" --> M04

    M12 --> M13["M13 Chi tiết quỹ, tài khoản"]
    M12 --> M14["M14 Phiếu thu/chi/chuyển quỹ"]

    THEM --> M10["M10 Quản lý danh mục"]
    THEM --> M11["M11 Hàng hoá"]
    THEM --> M15["M15 Báo cáo theo danh mục"]
    THEM --> M16["M16 Báo cáo theo hàng hoá"]
    THEM --> M20["M20 Cài đặt"]
    THEM --> M21["M21 Khách hàng, công nợ"]
    THEM --> M23["M23 Tồn kho"]
    M06 -. "ghi nợ" .-> M21
    M21 --> M22["M22 Thu nợ"]
    M09 --> M22
    M23 --> M24["M24 Phiếu kho"]
    M08 --> M25["M25 Chờ đồng bộ"]
    THEM --> M28["M28 Thùng rác"]

    M15 --> M16
    M16 --> M17["M17 Hoá đơn chứa hàng hoá"]
    M17 --> M09
    M15 --> M27["M27 Khoản chi"]
    M27 --> M14
```

M18 (bộ chọn thời gian) mở từ M08, M12, M13, M15, M16, M17, M27. M19 (xuất báo cáo) mở từ M12, M13, M15, M16, M17, M27. M26 (sao lưu dữ liệu) mở từ nút tài khoản, chỉ cấp cao nhất và Quản trị.

### 3.2 Menu

| Thiết bị | Chủ tiệm | Thu ngân |
|---|---|---|
| Điện thoại, menu dưới | Tổng quan · Đơn hàng · **Tạo đơn** (nút giữa) · Sổ quỹ · Thêm. Mỗi mục có biểu tượng trên nhãn | Tổng quan · Đơn hàng · **Tạo đơn** · Khách hàng · Tài khoản (mở trang "Tài khoản tôi"; nhãn ngắn cho vừa một dòng, sửa ở 1.29) |
| Mục "Thêm" | Danh mục, Hàng hoá, Khách hàng, Tồn kho, Báo cáo, Thùng rác, Cài đặt, Đổi mật khẩu, Đăng xuất | Không có |
| Máy tính, menu ngang | Tổng quan · Đơn hàng · Khách hàng · Sổ quỹ · Báo cáo · **Thêm ▾** (mở danh sách: Danh mục, Hàng hoá, Tồn kho) · nút **Tạo đơn hàng** · nút tài khoản (có Cài đặt). Menu luôn nằm trên một hàng | Tổng quan · Đơn hàng · Khách hàng · nút **Tạo đơn hàng** · nút tài khoản |

Nút tài khoản trên máy tính nằm ở góc phải, gồm hình tròn có chữ cái đầu của tên, tên và dấu ▾, ví dụ "(L) Lan ▾". Bấm vào mở họ tên đầy đủ, vai trò, Cài đặt (chỉ chủ tiệm), Đổi mật khẩu, Đăng xuất. Vì sao: menu ngang của chủ tiệm không có chỗ cho Đổi mật khẩu, Đăng xuất; cả hai vai trò dùng cùng một nút để dễ nhận ra ai đang đăng nhập. Trên điện thoại, đầu trang "Thêm" và "Tài khoản tôi" ghi "Đang đăng nhập" kèm họ tên đầy đủ.

Ngoài nút tài khoản, mọi chỗ ghi người (người tạo, người thu tiền, người huỷ, nhật ký, danh sách người dùng) dùng họ tên đầy đủ.

`[YC]` Trên điện thoại, người vào được nhiều phần thấy dải nút **Quản trị · Rửa xe · Nhà trọ** ở đầu các trang chính; trang con không có dải này. Quản trị chỉ hiện với cấp cao nhất và Quản trị, mở trang gom mọi mục cài đặt.

"Tài khoản tôi" chỉ có đổi mật khẩu và đăng xuất.

Cấp cao nhất có thêm mục **Sao lưu dữ liệu** → M26: trong nút tài khoản trên máy tính, trong trang Thêm trên điện thoại. Mục này có ở cả rửa xe và nhà trọ, mở cùng một trang.

### 3.3 Quy tắc quay lại

- Đi từ M03 sang M10/M11 rồi lưu: quay về **đúng đơn đang nhập**, đúng tab danh mục vừa dùng; hàng hoá mới hiện ngay trong danh sách.
- Đi xuống và quay lại trong báo cáo: giữ khoảng thời gian, cách sắp xếp và vị trí cuộn.
- Đang ở M03–M06 mà rời đi: đơn đang nhập được giữ trên máy đó. Lần sau bấm Tạo đơn, app hỏi: **Tiếp tục đơn đang nhập** hoặc **Bỏ và tạo đơn mới**.
- **Đăng xuất** `[ĐX]` (N28): còn đơn đang nhập thì app hỏi Lưu tạm / Bỏ đơn / Ở lại (ngoại tuyến không có Lưu tạm). Còn đơn chờ đồng bộ hoặc đơn đang chờ xác nhận thì chưa đăng xuất được. Đăng xuất xong thì xoá dữ liệu bán hàng trên máy.
- **Phiên hết hạn hoặc bị khoá** không phải đăng xuất: đơn đang nhập và đơn chờ vẫn giữ trên máy. Đơn đang nhập chỉ hiện lại với đúng người đó.

---

## 4. Luồng nghiệp vụ

### 4.1 Trạng thái đơn hàng

```mermaid
stateDiagram-v2
    [*] --> LuuTam: Lưu tạm
    [*] --> HoanTat: Thu tiền hoặc ghi nợ ngay
    LuuTam --> LuuTam: Sửa, thêm hàng
    LuuTam --> HoanTat: Thu đủ hoặc ghi nợ
    LuuTam --> DaHuy: Huỷ
    HoanTat --> DaHuy: Chủ tiệm huỷ, có lý do
    DaHuy --> [*]
    state "Lưu tạm" as LuuTam
    state "Hoàn tất" as HoanTat
    state "Đã huỷ" as DaHuy
```

- Hoá đơn **không sửa trực tiếp**. Sai thì chủ tiệm bấm **Huỷ và tạo lại** (mục 4.4) hoặc chỉ huỷ.
- Đơn đã huỷ không mở lại được.
- Trả đủ hay còn nợ **không phải trạng thái riêng**; app suy ra từ số còn nợ của hoá đơn.
- `[ĐX]` Đơn có **mã đơn** (DH000001) khi được lưu lần đầu và **mã hoá đơn** (HD000001) khi hoàn tất. Nhờ vậy huỷ đơn lưu tạm không làm dãy mã hoá đơn bị khuyết.

### 4.2 Luồng bán hàng

```mermaid
flowchart TD
    A["Bấm Tạo đơn hàng"] --> B["Chọn danh mục, bấm + ở hàng hoá"]
    B --> C{"Hàng hoá bật<br/>Nhập giá khi bán?"}
    C -- "Có" --> D["Nhập giá và nội dung công việc"]
    C -- "Không" --> E["Thêm ngay, áp giảm giá mặc định"]
    D --> F["Giỏ hàng"]
    E --> F
    F --> G{"Cần chỉnh?"}
    G -- "Có" --> H["Sửa số lượng, giảm giá, ghi chú"]
    H --> F
    G -- "Không" --> I{"Thu tiền ngay?"}
    I -- "Không, xe đang rửa" --> J["Lưu tạm"]
    J --> K["Mở lại từ Đơn đang chờ"]
    K --> F
    I -- "Có" --> L["Thanh toán"]
    L --> M["Đơn thành hoá đơn"]
    M --> N["Ghi doanh thu và tạo phiếu thu"]
```

### 4.3 Luồng thanh toán kết hợp

```mermaid
sequenceDiagram
    actor TN as Thu ngân
    participant APP as Màn thanh toán
    participant MC as Máy chủ
    participant QUY as Sổ quỹ

    TN->>APP: Mở thanh toán, phải trả 1.500.000đ
    TN->>APP: Nhập tiền mặt 500.000đ
    APP-->>TN: Còn thiếu 1.000.000đ
    TN->>APP: Thêm chuyển khoản 1.000.000đ, chọn tài khoản
    APP-->>TN: Đã đủ, mở nút Hoàn tất
    TN->>APP: Bấm Hoàn tất
    APP->>MC: Gửi đơn, mã đơn nhập, mã lần thanh toán
    MC->>MC: Tính lại tiền và kiểm tra
    MC->>QUY: Phiếu thu tiền mặt 500.000đ
    MC->>QUY: Phiếu thu tài khoản 1.000.000đ
    MC-->>APP: Hoá đơn HD000001
    APP-->>TN: Thanh toán thành công
```

**Chống trùng** `[ĐX]` dùng hai mã, đều do thiết bị sinh:

| Mã | Sinh khi nào | Dùng để |
|---|---|---|
| Mã chống trùng của đơn | Bắt đầu đơn mới; giữ nguyên suốt đời đơn | Gửi lại không tạo ra đơn thứ hai |
| Mã lần thanh toán | Mở màn thanh toán. Đã gửi mà chưa rõ kết quả thì **giữ nguyên mã**, kể cả khi mở lại app | Phân biệt "gửi lại" với "máy khác cũng thu tiền" |

Khi nhận yêu cầu thanh toán, máy chủ khoá đơn và kiểm tra **theo đúng thứ tự**:

1. Mã lần thanh toán đã có trong Đơn chờ xử lý: trả về kết quả hiện tại (đang chờ, hoá đơn đã ghi, hoặc đã bỏ kèm lý do), không ghi thêm.
2. Đơn đã có hoá đơn, **cùng** mã lần thanh toán: đây là gửi lại. Trả về hoá đơn cũ với trạng thái hiện tại, không ghi thêm. Thu ngân gửi lại sang ngày sau (mạng chậm qua 0 giờ) vẫn nhận đủ hoá đơn nếu chính người đó đã thu.
3. Đơn đã có hoá đơn và chưa huỷ, **khác** mã lần thanh toán: từ chối, báo "Đơn đã được thu tiền trên máy khác lúc 13:46. Đừng thu thêm tiền" và nút **Xem hoá đơn**.
4. Đơn đã huỷ: từ chối, báo trạng thái mới.
5. Đơn lưu tạm có phiên bản khác bản trên máy: từ chối, yêu cầu tải lại.
6. Có ghi nợ mà khách chưa được phép nợ, và người thu là thu ngân: từ chối.
7. Còn lại: tính lại tiền, ghi hoá đơn, phiếu thu, số nợ và trừ kho trong một thao tác.

Gửi lại lần Lưu tạm mà nội dung giống hệt bản trên máy chủ thì coi là thành công, không báo xung đột.

`[ĐX]` (N32) Lưu tạm có **khác** nội dung thì là một lần sửa, không phải gửi lại: cùng phiên bản thì lưu, khác phiên bản thì từ chối và yêu cầu tải lại (trường hợp 5). Đơn đã hoàn tất hoặc đã huỷ thì từ chối, báo trạng thái mới. Vì sao: mã chống trùng của đơn giữ suốt đời đơn; nếu coi mọi lần gửi cùng mã là gửi lại thì lần sửa sau sẽ bị bỏ mất.

Lưu hoá đơn và tạo phiếu thu là **một thao tác không tách rời**: hoặc thành công tất cả, hoặc không ghi gì.

**Đơn có ghi nợ bị mất kết nối khi đang gửi** `[ĐX]` (N27): sau 15 giây app **không** chuyển sang đơn ngoại tuyến và không báo thành công. Đơn ở trạng thái **Chờ xác nhận** (M25), bị khoá, không sửa và không thu lại được; vẫn tạo được đơn khác. Có kết nối thì app tự hỏi lại với cùng mã lần thanh toán:

- Máy chủ đã ghi: hiện hoá đơn.
- Chưa ghi: gửi lại với cùng mã; hoá đơn tính theo giờ máy chủ lúc ghi.
- Bị từ chối: mở khoá đơn, hiện lý do và quay về M06. Người bán kiểm tra số tiền đã cầm trước khi làm tiếp.

Phiên hết hạn hoặc người bán bị khoá thì chủ tiệm gửi hộ như mục 4.10; đơn vào Chờ xử lý.

### 4.4 Luồng huỷ đơn

```mermaid
flowchart TD
    A["Mở chi tiết đơn, bấm Huỷ đơn"] --> B{"Trạng thái đơn"}
    B -- "Lưu tạm" --> C["Xác nhận, lý do không bắt buộc"]
    C --> D["Đã huỷ, không ảnh hưởng quỹ và doanh thu"]
    B -- "Hoàn tất" --> E{"Là chủ tiệm?"}
    E -- "Không" --> F["Không có nút Huỷ"]
    E -- "Có" --> G["Bắt buộc nhập lý do"]
    G --> H["Hiện số tiền phải hoàn theo từng quỹ"]
    H --> I["Xác nhận"]
    I --> J["Trừ doanh thu của ngày bán"]
    I --> K["Tạo phiếu chi hoàn tiền, ngày huỷ, đúng quỹ đã nhận"]
    I --> L["Giữ đơn và phiếu thu cũ để tra cứu"]
```

Nếu thực tế hoàn bằng cách khác (khách chuyển khoản nhưng hoàn tiền mặt), chủ tiệm tạo thêm phiếu **chuyển quỹ** từ tiền mặt sang tài khoản với cùng số tiền, để hai quỹ khớp thực tế.

**Huỷ và tạo lại** `[ĐX]`, chỉ chủ tiệm, dùng khi hoá đơn nhập sai:

1. Nhập lý do và xác nhận như huỷ thường.
2. Trong cùng một thao tác, máy chủ huỷ hoá đơn cũ và tạo một **đơn lưu tạm mới**, chép khách, biển số, dòng hàng, giá và giảm giá. Không chép khoản thanh toán.
3. App mở đơn mới ở M04. Chủ tiệm sửa chỗ sai rồi thanh toán lại, kể cả khi chỉ sai hình thức thanh toán.

- Doanh thu của đơn mới tính vào **ngày thanh toán lại**, không ghi lùi ngày. Nếu khác ngày bán cũ, màn xác nhận báo: "Doanh thu 1.500.000đ sẽ chuyển từ ngày 01/12/2026 sang ngày thanh toán lại".
- Phiếu hoàn tiền và phiếu thu mới bù trừ nhau trong sổ. Nếu số phải trả không đổi thì không cần trả và thu lại tiền thật với khách.

**Xoá hoá đơn** `[YC]` (F54), chỉ cấp cao nhất và Quản trị, dùng cho hoá đơn nhập thử hoặc ghi nhầm mà không có tiền thật:

1. Xoá được cả hoá đơn đang hiệu lực và đã huỷ. Phải gõ lại mã hoá đơn.
2. Trong cùng một thao tác, hoá đơn và mọi phiếu của nó vào Thùng rác, số liệu như chưa từng có hoá đơn (mục 6.1, quy tắc 23). Không có phiếu hoàn tiền.
3. Khôi phục được trong 30 ngày, sau đó xoá hẳn (mục 4.12).

- Một phiếu thu nợ trả chung cho hoá đơn khác: chưa xoá được; xoá hoặc huỷ phiếu thu nợ đó trước.
- Trả lại tiền thật cho khách thì dùng **Huỷ**, không dùng Xoá.

### 4.5 Luồng báo cáo 3 cấp

```mermaid
flowchart LR
    A["Cấp 1<br/>Danh mục"] -- "bấm Nhớt" --> B["Cấp 2<br/>Hàng hoá trong Nhớt"]
    B -- "bấm Nhớt (lít)" --> C["Cấp 3<br/>Hoá đơn có Nhớt (lít)"]
    C -- "bấm HD000001" --> D["Chi tiết hoá đơn"]
    X["Mở thẳng báo cáo hàng hoá"] --> B2["Cấp 2<br/>Tất cả hàng hoá"]
    B2 --> C2["Cấp 3<br/>Mọi hoá đơn có hàng hoá đó"]
    C2 --> D
```

Khoảng thời gian được giữ ở mọi cấp. Đi qua danh mục nào thì cấp 3 chỉ lấy các lần bán **thuộc danh mục đó lúc bán**. Vì vậy tổng luôn khớp, kể cả khi hàng hoá đã chuyển sang danh mục khác.

### 4.6 Luồng phụ thu công việc thêm

1. Khách yêu cầu sửa thêm hoặc làm thêm việc.
2. Mở đơn lưu tạm của xe, hoặc đơn đang nhập.
3. Vào danh mục **Dịch vụ khác**, bấm + ở "Công việc phát sinh".
4. Nhập giá, ví dụ 50.000đ, và nội dung, ví dụ "Thay bóng đèn".
5. Dòng này tính vào đơn, doanh thu và báo cáo như mọi hàng hoá khác.

### 4.7 Luồng bắt đầu sử dụng

1. Đăng nhập chủ tiệm, nhập tên tiệm.
2. Tạo tài khoản nhận tiền; kiểm tra 8 danh mục, giá mẫu; bổ sung hàng hoá còn thiếu.
   Bật theo dõi tồn kho cho hàng hoá; tồn ban đầu ở bước này là số thử.
3. Tạo tài khoản cho thu ngân.
4. Nhập số dư thử, bán thử vài đơn, huỷ thử, đối chiếu doanh thu và quỹ.
5. `[ĐX]` Người vận hành máy chủ **xoá dữ liệu thử một lần**: đơn hàng, khoản thanh toán, giao dịch quỹ, phiếu thu nợ, phiếu và biến động kho, đơn chờ xử lý; đưa số dư, tồn và giá vốn của hàng theo dõi kho về 0 và các dãy mã đơn, hoá đơn, phiếu về đầu. Giữ lại danh mục, hàng hoá, khách hàng, người dùng, thiết bị, hình thức, tài khoản và nhật ký. Trước đó mọi điện thoại phải đồng bộ hết và đăng xuất. Sao lưu trước khi xoá. App **không có nút** cho việc này, để tránh xoá nhầm khi đã dùng thật. Lệnh in tên tiệm, tên cơ sở dữ liệu, số hoá đơn sẽ xoá và bắt gõ lại tên cơ sở dữ liệu. Đơn bán thử còn sót trên máy, gửi lên sau khi xoá, vào Chờ xử lý (mục 4.10).
6. Đếm tiền và hàng, nhập tồn ban đầu, số dư ban đầu thật và ngày bắt đầu của từng quỹ, rồi bắt đầu bán.

### 4.8 Luồng khách nợ `[YC]`, chi tiết `[ĐX]`

```mermaid
flowchart TD
    A["Màn thanh toán: nhập tiền khách trả"] --> B{"Còn thiếu?"}
    B -- "Không" --> C["Hoàn tất, trả đủ"]
    B -- "Có" --> D["Bật Ghi nợ phần còn thiếu, chọn khách"]
    D --> E{"Khách được phép nợ,<br/>hoặc người bán là chủ tiệm?"}
    E -- "Không" --> F["Thu đủ hoặc nhờ chủ tiệm"]
    E -- "Có" --> G["Hoàn tất: ghi đủ doanh thu,<br/>quỹ chỉ ghi phần đã trả"]
    G --> H["Thu nợ một hoặc nhiều lần"]
    H --> I["Quỹ tăng, nợ giảm, doanh thu không đổi"]
```

- Khách nợ phải có trong danh sách khách hàng: có tên, và có số điện thoại hoặc biển số. Khách đã ngừng dùng thì không ghi nợ được, kể cả chủ tiệm.
- Tên, số điện thoại, biển số trên hoá đơn giữ như người bán nhập ở M04; máy chủ không tự chép từ khách nợ.
- Thu nợ: chọn khách, nhập số tiền, hình thức và tài khoản. App trừ vào **hoá đơn cũ nhất trước**; có thể chọn một hoá đơn cụ thể.
- Huỷ hoá đơn còn nợ: xoá phần nợ còn lại và hoàn đúng số tiền đã thu, kể cả tiền thu nợ, về đúng quỹ đã nhận.

### 4.9 Luồng kho và giá vốn `[YC]`, chi tiết `[ĐX]`

1. Bật **Theo dõi tồn kho** cho hàng hoá như nhớt, nước kính, phụ tùng. Dịch vụ để tắt.
2. Nhập tồn ban đầu: số lượng **đếm thực tế** và giá vốn một đơn vị. Lỡ bán trước khi nhập thì vẫn nhập được (mục 6.6).
3. Mua thêm hàng: tạo phiếu nhập. Tồn tăng, giá vốn tính lại theo bình quân. Chọn quỹ đã trả tiền thì app tạo luôn phiếu chi; không chọn thì không ảnh hưởng quỹ.
4. Đơn hoàn tất thì trừ kho. Đơn lưu tạm chưa trừ và không giữ hàng.
5. Huỷ hoá đơn: hàng trở lại kho, nhưng chỉ với phần hoá đơn đó đã trừ kho (mục 6.6). Hàng thực tế đã dùng mất (ví dụ nhớt đã thay) thì giảm bằng phiếu kiểm kho.
6. Định kỳ đếm hàng, nhập số thực tế vào phiếu kiểm kho; app ghi phần chênh lệch.

### 4.10 Luồng bán khi mất mạng `[ĐX]`

"Mất mạng" nghĩa là điện thoại **không liên lạc được với máy chủ**. Giải pháp có 3 lớp:

| Lớp | Cách làm | Xử lý được |
|---|---|---|
| 1. Tránh mất kết nối | Máy chủ ở ngay trong tiệm, điện thoại đi qua Wi-Fi; bộ lưu điện cho máy tính **và** bộ phát Wi-Fi. Khi lên VPS: điện thoại chuyển sang 4G | Nhà mạng hỏng, cúp điện ngắn |
| 2. Bán ngoại tuyến | App lưu đơn trên điện thoại, có kết nối lại thì tự gửi | Máy tính tắt, hỏng; Wi-Fi hỏng; VPS không vào được |
| 3. Sổ giấy | Ghi giờ, biển số, món, số tiền, hình thức | Điện thoại cũng không dùng được |

```mermaid
flowchart TD
    A["Bấm Hoàn tất, không tới được máy chủ"] --> B["Lưu đơn trên điện thoại,<br/>mã tạm, chờ đồng bộ"]
    B --> C["Có kết nối: tự gửi theo thứ tự bán"]
    C --> D{"Máy chủ kiểm tra"}
    D -- "Hợp lệ" --> E["Cấp mã HD, ghi doanh thu,<br/>phiếu thu, trừ kho"]
    D -- "Đã nhận trước đó" --> F["Trả về hoá đơn cũ, không ghi thêm"]
    D -- "Bị vướng" --> G["Đơn chờ xử lý, chưa vào doanh thu"]
    G --> H["Chủ tiệm: Ghi thành hoá đơn,<br/>hoặc Bỏ kèm lý do"]
```

**Tự lưu:** mọi thay đổi của đơn đang nhập và đơn đã thu được lưu ngay trên điện thoại, không cần bấm nút. Có kết nối thì đơn đã thu tự gửi; không cần thao tác nếu đơn không bị vướng. Đơn đang nhập chưa bấm Lưu tạm vẫn chỉ ở máy đó.

**Khi ngoại tuyến:**

| Làm được | Không làm được |
|---|---|
| Tạo đơn mới từ danh sách hàng hoá và giá đã tải | Ghi nợ, thu nợ |
| Thu đủ tiền mặt, chuyển khoản hoặc kết hợp | Huỷ hoá đơn, huỷ và tạo lại |
| Mở và thu tiền đơn lưu tạm đã tải về máy, có cảnh báo "Chỉ một máy thu tiền đơn này" | Lưu tạm lên máy chủ; đơn đang nhập chỉ giữ ở máy này |
| Xem các đơn đã bán trên máy này | Quỹ, báo cáo, kho, sửa hàng hoá |

**Quy tắc đồng bộ:**

1. Đơn dùng đúng hai mã chống trùng ở mục 4.3, nên gửi lại nhiều lần vẫn chỉ ghi một lần. Nếu mất kết nối ngay sau khi bấm Hoàn tất, app giữ nguyên mã và chuyển đơn đó sang chờ đồng bộ sau 15 giây. Đơn có ghi nợ làm theo mục 4.3, không chuyển sang chờ đồng bộ.
2. Mã tạm dạng `T-A3-0001` (A3 là mã thiết bị, máy chủ cấp khi đăng nhập lần đầu trên máy đó; xoá dữ liệu trình duyệt thì được cấp mã mới). Mã HD cấp lúc đồng bộ, nên thứ tự mã HD có thể khác thứ tự giờ bán.
3. **Giờ bán** = giờ điện thoại đã chỉnh theo độ lệch với máy chủ đo ở lần kết nối gần nhất **trước lúc bán**. Giờ máy chủ của lần kết nối đó được lưu kèm trong đơn và không đổi khi có kết nối lại. Doanh thu và phiếu thu ghi theo giờ bán. Kho và giá vốn ghi lúc đồng bộ.
4. Giá lấy theo bản đã lưu trên máy lúc bán; máy chủ tính lại phép tính. Giá khác giá hiện tại thì vẫn ghi và thêm dòng nhật ký.
5. Đơn **bị vướng** khi: đơn lưu tạm đã được máy khác thu, sửa hoặc huỷ; tính lại ra số tiền khác; tài khoản hoặc hình thức không còn dùng; người bán đã bị khoá; đơn do chủ tiệm gửi hộ; giờ bán ở tương lai, sớm hơn **giờ kết nối lưu kèm trong đơn**, hoặc cũ hơn 7 ngày; giờ bán trước lần xoá dữ liệu thử gần nhất; giờ bán trước **ngày bắt đầu của quỹ** nhận tiền. Không so với thời điểm đồng bộ.
6. Xử lý đơn vướng: **Ghi thành hoá đơn** (tạo đơn riêng, số tiền theo quy tắc 8, chủ tiệm chọn lại hình thức, tài khoản hoặc giờ nếu chúng là chỗ vướng), hoặc **Bỏ** khi thực tế không giữ tiền hoặc đã trả lại khách, bắt buộc có lý do. Đơn bán trước ngày bắt đầu của quỹ chưa ghi được cho tới khi chủ tiệm sửa ngày bắt đầu và số dư ban đầu của quỹ (M13), hoặc chọn lại quỹ, giờ bán.
7. Còn đơn chờ đồng bộ hoặc chờ xác nhận thì không đăng xuất được. Đơn chờ quá 24 giờ: cảnh báo đỏ.
8. `[ĐX]` (N24) **Đơn vướng có số tiền lệch.** Màn xử lý hiện cả hai số: số thực giữ (đã trừ tiền thối) và số máy chủ tính. Đơn có ghi nợ thì so **thực giữ + phần ghi nợ** với số máy chủ tính; phần ghi nợ giữ nguyên, không bị coi là thu thiếu.
   - Thu **dư**: hoá đơn ghi số máy chủ tính. Phần dư ghi phiếu **thu khác** vào quỹ đã nhận, lấy từ khoản tiền mặt trước, thiếu thì lấy từ các khoản sau cùng. Trả lại khách thì chủ tiệm tạo phiếu chi. Ví dụ thực giữ 95.000đ, máy chủ tính 90.000đ: hoá đơn 90.000đ, thu khác 5.000đ.
   - Thu **thiếu**: cộng phần thiếu vào giảm giá cả đơn (VNĐ) rồi chia lại theo quy tắc 5 mục 6.1. Ví dụ thực giữ 85.000đ, máy chủ tính 90.000đ: giảm thêm 5.000đ, hoá đơn 85.000đ. Đơn đang giảm cả đơn theo % thì đổi sang giảm VNĐ: mức giảm mới = số tiền giảm % đã tính + phần thiếu.
   - Huỷ hoá đơn này thì chỉ hoàn số ghi trên hoá đơn; phiếu thu khác giữ nguyên.
9. Đơn tạo khi xử lý giữ mã lần thanh toán. Mã chống trùng đã thuộc đơn khác thì máy chủ sinh mã mới. Đơn lưu tạm gốc không tự đổi; nếu còn thì app nhắc chủ tiệm kiểm tra và huỷ.
10. `[ĐX]` (N26) **Gửi hộ.** Người bán bị khoá hoặc không đăng nhập lại được thì chủ tiệm đăng nhập trên chính điện thoại đó, mở M25 và bấm **Gửi hộ**. Máy chủ kiểm tra người gửi là chủ tiệm, lưu cả người bán và người gửi. Mã đã ghi trước đó thì trả về kết quả cũ; còn lại đều vào Chờ xử lý, không tự thành hoá đơn. Thu ngân khác đăng nhập trên máy đó không xem và không gửi được các đơn này.

**Ghi giấy khi cúp điện** `[YC]`, chi tiết `[ĐX]`:

1. Cúp điện mà điện thoại còn dùng được thì vẫn bán trên app được; người bán cũng có thể ghi giấy. **Mỗi đơn chỉ ghi ở một nơi**, trên app hoặc trên giấy.
2. Trên giấy ghi: giờ, biển số hoặc tên khách, món, số lượng, giảm giá, số tiền, hình thức, người bán. Khách nợ thì ghi rõ số còn nợ.
3. Có điện lại: mở app, chờ M25 báo "Mọi đơn đã đồng bộ", rồi mới nhập từng đơn giấy như đơn bình thường. Ghi chú dòng hàng: "Nhập từ sổ giấy 14:05 01/12". Đơn lưu tạm của xe đó còn trong app thì mở ra thu tiền, không tạo đơn mới.
4. Nhập xong đơn nào thì ghi mã HD lên tờ giấy để không nhập hai lần. Cuối ngày đối chiếu tiền đếm được với sổ quỹ. Giữ giấy ít nhất đến khi đối chiếu xong.
5. Thu ngân và chủ tiệm đều nhập được; quyền ghi nợ vẫn theo mục 2.2.
6. `[ĐX]` (N30) Doanh thu và phiếu thu tính theo **lúc nhập vào app**, không ghi lùi ngày. Vì vậy nên nhập trong ngày; để sang hôm sau thì doanh thu nằm ở ngày hôm sau.

**Giới hạn cần biết:** đơn chưa đồng bộ chỉ nằm trên điện thoại đó. Mất máy, xoá app hoặc xoá dữ liệu trình duyệt là **mất đơn**. Vì vậy phải cài app ra màn hình chính và mở lại app khi có kết nối. Không dựa vào đồng bộ nền vì iPhone không hỗ trợ ổn định.

### 4.11 Luồng tải và nạp bản sao lưu `[YC]`, chi tiết `[ĐX]`

 Cấp cao nhất tự tải bản sao lưu về máy cá nhân, mỗi tuần một lần hoặc lúc nào cần, và nạp lại được khi có sự cố. Mỗi lần tải hay nạp, chọn **Cả hai**, **Rửa xe** hoặc **Nhà trọ** `[YC]`. Hai phần độc lập với nhau, kể cả khi nằm chung một file. Đây là lớp **phụ**, không thay sao lưu tự động ở mục 11.4. Chỉ có thêm, không đổi các chức năng khác.

**Mỗi phần có gì:**

| | Phần rửa xe | Phần nhà trọ |
|---|---|---|
| Dữ liệu riêng | Danh mục, hàng hoá, đơn, quỹ, khách nợ, kho, đơn chờ xử lý, thiết bị | Khu, phòng, khách thuê, ảnh CCCD, hợp đồng, chỉ số, hoá đơn, quỹ khu, việc giao khu |
| Bộ đếm mã | Mã của rửa xe và mã thiết bị | Mã của các khu |
| Nhật ký | Phần xem được ở M20 | Phần xem được ở PM14 |
| Phần chung, có ở cả hai để mỗi phần tự nạp được | Thông tin tiệm; tài khoản chủ tiệm, thu ngân, cấp cao nhất và người có tên trong dữ liệu rửa xe | Thông tin tiệm; tài khoản quản lý khu, chủ tiệm được giao khu, cấp cao nhất và người có tên trong dữ liệu nhà trọ |

File chỉ rửa xe không có dữ liệu nhà trọ và ngược lại. File **cả hai** gồm đủ hai phần, lấy tại cùng một thời điểm, một mật khẩu; nạp được cả hai hoặc chỉ một phần trong đó. Hai file riêng tải ở hai lúc khác nhau vẫn dùng được cùng nhau, vì tiền xe và tiền trọ không liên quan.

**Tải về** (F50):

1. Cấp cao nhất mở M26, chọn Cả hai (chọn sẵn), Rửa xe hoặc Nhà trọ, nhập lại mật khẩu đăng nhập, đặt mật khẩu cho file (gõ hai lần) rồi bấm **Tải bản sao lưu**.
2. Máy chủ đọc dữ liệu **tại một thời điểm**, mã hoá rồi gửi về. Việc bán hàng vẫn chạy bình thường. Mỗi lúc chỉ có một lần tải.
3. File có mật khẩu người dùng ở dạng không đọc ngược được, không có phiên đăng nhập. File ghi kèm **gồm phần nào**, giờ tạo, tên tiệm, phiên bản cấu trúc dữ liệu và phiên bản app.
4. Lỗi giữa chừng thì báo tải hỏng. File thiếu không nạp được.

**Nạp vào hệ thống đang chạy** (F51), dùng khi hệ thống bị lùi về dữ liệu cũ hơn file:

1. Làm ngoài giờ bán, **ngay sau khi khôi phục và trước khi ghi tiếp** ở phần đó. Phần đó đã có đơn hay phiếu mới thì hai bên rẽ nhánh, không nạp được nữa (quy tắc 3).
2. Ở M26 chọn file, nhập mật khẩu file và mật khẩu đăng nhập. Máy chủ so **riêng từng phần** có trong file và báo kết quả từng phần; lúc này chưa đổi gì.
3. Chọn phần muốn nạp. Chỉ chọn được phần có kết quả "File mới hơn"; một phần bị rẽ nhánh không cản phần kia. Rồi gõ lại tên tiệm để xác nhận.
4. Máy chủ khoá việc ghi của phần đang nạp, **so lại lần nữa**, rồi nạp trong **một transaction**. Chọn cả hai thì hoặc xong cả hai, hoặc không đổi gì. Nạp xong kiểm tra số dòng từng bảng, tổng tiền hoá đơn, số dư quỹ, công nợ và tồn kho (nhà trọ: tổng hoá đơn, đã thu, cọc đang giữ, số dư quỹ khu) theo file; không khớp thì huỷ. Lỗi ở bất kỳ bước nào thì dữ liệu như trước khi nạp.
5. Nạp một phần thì **không đổi dữ liệu phần kia**. Nạp rửa xe hoặc cả hai: mọi người đăng nhập lại, kể cả người chỉ dùng nhà trọ, vì danh sách thiết bị dùng chung. Chỉ nạp nhà trọ: chỉ người có tài khoản bị đổi mới phải đăng nhập lại, việc bán hàng không gián đoạn. Đơn chờ đồng bộ trên điện thoại không mất và tự gửi lên sau.

**Nạp vào máy chủ mới, còn trống:** admin chạy lệnh `import-backup all`, `import-backup car-wash` hoặc `import-backup rental` (mục 16.6) tuỳ phần cần nạp; hai file riêng thì nạp lần lượt, thứ tự nào cũng được. Chạy sau khi chạy migration và **trước** khi tạo người dùng nào. Có thể chỉ nạp một phần; phần kia nạp sau, trước khi tạo thêm người dùng. Không dùng nút, vì tài khoản tạo trước sẽ trùng số với dữ liệu trong file. Nạp xong, người dùng và mật khẩu theo file.

**Quy tắc so file với dữ liệu đang có:**

1. So riêng từng phần có trong file; phần này không ảnh hưởng kết quả phần kia. So từng bản ghi theo mã số, giờ tạo, giờ sửa và mã chống trùng. Không so theo tên hay số tiền.
2. Kết quả:

| Kết quả | Khi nào | App làm gì |
|---|---|---|
| File mới hơn | Mọi bản ghi đang có đều có trong file với cùng giờ tạo, giờ sửa trong file bằng hoặc mới hơn, và file có phần mới hơn | Cho nạp: thêm bản ghi còn thiếu, cập nhật bản ghi có giờ sửa mới hơn |
| Đã đủ | File giống hoặc cũ hơn dữ liệu đang có | Không nạp, báo "Hệ thống đã có đủ dữ liệu của file này" |
| Rẽ nhánh | Mỗi bên có phần mà bên kia không có | Không nạp. Hiện số bản ghi khác nhau theo loại và mã đơn, mã phiếu để đối chiếu theo trường hợp 46 |
| Không dùng được | File của tiệm khác, hoặc không có phần cần nạp; cùng số tài khoản mà là hai người khác nhau; khác phiên bản cấu trúc dữ liệu; sai mật khẩu hoặc file hỏng; phần đó đã xoá dữ liệu thử sau khi tạo file | Không nạp, nói rõ lý do |

3. Bản ghi đang có mà được tạo hoặc sửa **sau giờ tạo file** là phần mới của hệ thống, không phải phần thiếu. File cũng có phần mới hơn thì là rẽ nhánh. App **không tự gộp** hai nhánh: hai bên có thể cùng có mã HD000120 cho hai đơn khác nhau, gộp sẽ sai quỹ, công nợ, tồn kho và giá vốn.
4. **Mục trong Thùng rác** vẫn nằm trong dữ liệu và trong file, nên so và nạp như bản ghi bị sửa. **Mục đã xoá hẳn** (mục 4.12) để lại một dòng ở `ban_ghi_da_xoa`: bên kia không có dòng đó thì nạp là xoá theo, không tính là thiếu dữ liệu. Nhà trọ đã xoá hẳn (PF25) nhận ra nhờ dòng nhật ký xoá. Món bỏ khỏi đơn lưu tạm, hợp đồng tạo nhầm, ảnh CCCD: tạo trước giờ tạo file mà file không có nghĩa là đã xoá. File thiếu hoá đơn hay phiếu mà không có dấu đã xoá là rẽ nhánh hoặc file cũ hơn.
5. Không tính vào phép so: phiên đăng nhập, thiết bị, nhật ký và tài khoản người dùng. Nếu tính thì chỉ cần đăng nhập để bấm nút nạp đã thành rẽ nhánh. Khi nạp rửa xe hoặc cả hai: kết thúc mọi phiên, thiết bị lấy theo file, máy chưa có trong file tự đăng ký lại lúc đăng nhập. Chỉ nạp nhà trọ thì không đụng tới phiên và thiết bị, trừ phiên của người có tài khoản bị đổi. Mọi trường hợp: **nhật ký giữ cả hai bên**, dòng trùng số thì cấp số mới cho dòng thêm vào.
6. **Tài khoản dùng chung hai phần** nên xử lý riêng: thiếu thì thêm; đã có thì giữ bản có giờ sửa mới hơn (họ tên, mật khẩu, vai trò, khoá, đã xoá). Trang nạp hiện trước tên các tài khoản sẽ thêm hoặc đổi.
7. Bộ đếm mã lấy số lớn hơn của hai bên, nên mã mới không trùng mã đã cấp.

Ví dụ: hệ thống bị lùi về 10/12, còn đơn 1–400. File tải ngày 17/12 có đơn 1–500. Nạp xong có đủ đơn 1–500; đơn 401–500 được thêm, đơn cũ có thay đổi được cập nhật. Những gì ghi sau lúc tải file thì file không có.

### 4.12 Xoá, Thùng rác và bảng ảnh hưởng `[YC]`

Mọi phần người dùng nhập được đều xoá được. Xoá là vào Thùng rác, khôi phục được trong **30 ngày**, sau đó máy chủ tự **xoá hẳn** khỏi cơ sở dữ liệu. Cấp cao nhất và Quản trị bấm **Xoá hẳn** được trước hạn.

**Xoá gì thì mất gì**

| Nhóm | Mục | Khi xoá |
|---|---|---|
| Phần riêng | Hoá đơn, đơn lưu tạm, khách hàng, phiếu thu nợ, phiếu quỹ, phiếu kho; phòng, khách thuê, hoá đơn phòng, phiếu của khu | Mất mọi dữ liệu đi cùng. Ví dụ xoá khách là mất mọi hoá đơn, phiếu thu nợ của khách; xoá phòng là mất hợp đồng, hoá đơn, phiếu của phòng. Còn nợ, còn người thuê không chặn, chỉ cảnh báo |
| Phần dùng chung | Hàng hoá, danh mục, tài khoản ngân hàng, hình thức thanh toán, loại chi, phí dịch vụ, người dùng | Chỉ mất chính nó. Hoá đơn, phiếu cũ giữ nguyên và vẫn ghi tên, kể cả sau khi xoá hẳn |

Không có nút xoá: nhật ký, thông tin tiệm, quỹ tiền mặt, đơn chờ xử lý, chỉ số điện nước. Nhật ký và biến động kho vẫn giữ sau khi xoá hẳn.

**Các bước**

1. Bấm Xoá. Máy chủ **làm thử đúng việc đó rồi huỷ**, trả về bảng ảnh hưởng: số dòng mất theo, từng quỹ, doanh thu, số nợ, tồn kho trước và sau. Quỹ hoặc kho âm, phòng đang có người thuê thì chữ đỏ.
2. Mục đã dùng: gõ lại tên hoặc mã. Mục chưa dùng lần nào: chỉ hỏi lại.
3. Xác nhận. Số liệu đã khác bảng vừa xem thì máy chủ từ chối, app hiện lại bảng mới.
4. Khôi phục cũng hiện bảng ảnh hưởng trước. Khôi phục xong mọi số về đúng ngày cũ.

**Khi nào chưa xoá được**

| Mục | Làm trước |
|---|---|
| Hoá đơn có phiếu thu nợ trả chung cho hoá đơn khác | Xoá hoặc huỷ phiếu đó |
| Phiếu thu nợ đã trừ vào hoá đơn đã huỷ | Xoá hoá đơn đó, vì lúc huỷ đã hoàn phần tiền này |
| Phiếu quỹ đi theo hoá đơn, phiếu thu nợ, phiếu nhập | Xoá hoá đơn hoặc phiếu gốc |
| Phiếu tồn ban đầu, hàng đã nhập hoặc bán sau đó | Dùng phiếu kiểm kho |
| Hàng hoá còn tồn | Kiểm kho về 0 |
| Danh mục còn danh mục con hoặc hàng hoá | Chuyển hoặc xoá các mục đó |
| Tài khoản mặc định, đang gắn với hình thức thanh toán, còn số dư | Chọn tài khoản khác, chuyển hết tiền |
| Hình thức thanh toán cuối cùng, chủ tiệm cuối cùng, chính mình | Không xoá được |

**Khôi phục bị từ chối** khi trả lại sẽ sai sổ, ví dụ khách hoặc tài khoản của phiếu đang ở Thùng rác (khôi phục mục đó trước), hoá đơn đã được trả bằng phiếu khác. App ghi rõ cần làm gì.

**Chi tiết**

- Xoá phiếu kho: tồn về như chưa có phiếu; giá vốn tính lại từ lúc đó, lãi của đơn đã bán giữ nguyên.
- Xoá hoặc huỷ phiếu cũ làm tài khoản đã xoá lệch khác 0: Sổ quỹ vẫn hiện tài khoản đó để tổng quỹ đúng.
- Xoá hoặc huỷ hoá đơn cũ làm hàng đã xoá có tồn khác 0: hàng hiện lại ở trạng thái ngừng bán để còn kiểm kho.
- Xoá người dùng: đăng xuất mọi máy ngay. Xoá hẳn thì bỏ tên đăng nhập, mật khẩu, chỉ giữ họ tên cho đơn cũ.
- Mục đã xoá hẳn để lại số bản ghi ở `ban_ghi_da_xoa`, không có nội dung, để bản sao lưu cũ không đưa dữ liệu trở lại (mục 4.11).
- Đơn gửi lại của hoá đơn đang ở Thùng rác bị từ chối, không tạo hoá đơn mới.
- Xoá hẳn một mục thì xoá hẳn luôn những lần xoá khác dựa vào nó, ví dụ hoá đơn xoá trước khi xoá khách đó.
