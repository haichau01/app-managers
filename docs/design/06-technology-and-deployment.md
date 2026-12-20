# Phần 6: Công nghệ và triển khai (mục 16)

[Mục lục](README.md) · Phần trước: [Vận hành và kế hoạch](05-quality-and-plan.md)

Phần này dành cho lập trình viên và admin vận hành. **Admin** là người cài đặt, sao lưu và chăm sóc máy chủ, chính là "người vận hành" ở các phần khác. Admin không phải một vai trò trong app; các vai trò trong app ở mục 2.1.

---

## 16. Công nghệ và triển khai

### 16.1 Công nghệ

| Phần | Lựa chọn | Nguồn |
|---|---|---|
| Backend (phần chạy trên máy chủ) | C# | `[YC]` |
| | ASP.NET Core Web API, .NET 10 (bản hỗ trợ dài hạn), EF Core | `[ĐX]` |
| Frontend (phần người dùng thấy) | React | `[YC]` |
| | TypeScript, Vite; làm thành PWA, tức web app cài được ra màn hình chính | `[ĐX]` |
| Cơ sở dữ liệu | PostgreSQL 17: miễn phí, chạy giống nhau ở máy cá nhân và VPS, hỗ trợ sao lưu liên tục | `[ĐX]` |
| Đóng gói | Docker Compose, dùng container Linux ở cả hai giai đoạn | `[ĐX]` |
| Đăng nhập | Cookie `HttpOnly`, `Secure`, `SameSite=Lax`; phiên lưu ở bảng `phien_dang_nhap` | `[ĐX]` |
| Xuất file | Excel: ClosedXML (MIT). PDF: không dùng thư viện, lưu từ bản in của app qua hộp thoại in của trình duyệt | `[ĐX]` |

Backend phục vụ luôn file React đã build, nên cả app chỉ có một địa chỉ và không cần cấu hình CORS.

### 16.2 Điểm dễ sai khi lập trình `[ĐX]`

| Việc | Cách làm |
|---|---|
| Làm tròn tiền | `Math.Round` của C# mặc định làm tròn 0,5 về số chẵn, trái quy tắc 6.1. Luôn dùng `MidpointRounding.AwayFromZero` qua **một hàm chung** |
| Kiểu dữ liệu | Tiền: `long` và `bigint`. Số lượng, phần trăm: `decimal` và `numeric`. Không dùng `double` |
| Tính tiền ở React | Chỉ để xem trước. Đổi số lượng sang số nguyên phần nghìn rồi tính bằng `BigInt`, không nhân số thập phân của JavaScript. Dùng chung bộ ví dụ 6.2 để kiểm thử cả hai phía |
| Thời gian | Lưu `timestamptz` theo UTC; chia ngày theo `Asia/Ho_Chi_Minh` |
| Thanh toán | Một transaction: khoá dòng đơn bằng `SELECT ... FOR UPDATE`, kiểm tra theo thứ tự ở mục 4.3, ghi hoá đơn và phiếu thu |
| Mã HD, DH, phiếu | Dùng bảng `bo_dem` (mục 9.3), tăng trong cùng transaction. `SEQUENCE` của PostgreSQL có thể bỏ số khi giao dịch lỗi |
| Phiếu thu/chi/chuyển quỹ | Mã chống trùng sinh khi mở form, ràng buộc không trùng ở cơ sở dữ liệu. Hai đầu chuyển quỹ ghi trong một transaction |
| Gửi lại cùng mã chống trùng | Phiếu thu nợ, phiếu kho, phiếu quỹ: khoá mã, tìm bản đã ghi. Nội dung người dùng nhập giống hệt thì trả kết quả cũ; **khác thì từ chối** và trả mã phiếu đã ghi (N31). Lưu tạm theo N32 ở mục 4.3. Vì sao: chỉ có ràng buộc không trùng thì máy chủ lặng lẽ trả phiếu cũ, người dùng tưởng đã ghi số mới. |
| Trừ kho, thu nợ | Trong cùng transaction: khoá đơn, rồi khách, rồi hàng hoá **theo thứ tự id** để tránh hai giao dịch chờ nhau. Với phiếu kho cũng khoá hàng hoá theo id |
| Huỷ phiếu, khoá người dùng | Khoá phiếu (sau đơn, trước khách) rồi mới đọc trạng thái; đã huỷ thì không ghi thêm (N33). Khoá người dùng: khoá mọi chủ tiệm đang hoạt động theo id rồi mới đếm (N34). Thứ tự khoá đầy đủ ở [quy ước code](../code-conventions.md#ghi-dữ-liệu). Vì sao: thứ tự khoá ở trên chưa có phiếu và người dùng, nên hai lần huỷ song song có thể trừ kho hai lần. |
| Giá vốn | Dùng kiểu trả về riêng cho thu ngân, không có trường giá vốn; không chỉ ẩn ở React |
| Ngoại tuyến | Service worker lưu sẵn app; danh mục, đơn lưu tạm và hàng đợi nằm trong IndexedDB; gọi `navigator.storage.persist()`. Gửi lại khi mở app, khi có mạng và mỗi 30 giây khi app đang mở. Mỗi lần kết nối được thì lưu giờ máy chủ và độ lệch; lúc bán chép hai giá trị này vào đơn, không cập nhật lại về sau. Kiểm tra kết nối bằng cách gọi máy chủ, không chỉ dựa vào `navigator.onLine` |
| Cập nhật app | Không đổi cấu trúc hàng đợi làm mất đơn cũ; máy chủ phải nhận được đơn từ bản app liền trước |
| Dữ liệu trên điện thoại | Chỉ lưu phần cần để bán; không lưu giá vốn, báo cáo, quỹ. Chủ động đăng xuất thì xoá, trừ mã cài đặt của thiết bị. Phiên hết hạn hoặc bị khoá thì giữ đơn đang nhập và đơn chờ, chỉ đúng người được xem (mục 3.3); chủ tiệm xem được đơn chờ để gửi hộ |
| Tìm không dấu | Lưu thêm tên đã bỏ dấu, viết thường; nhớ đổi "đ" thành "d" |

### 16.3 Giai đoạn A: máy tính cá nhân

Cách cài từng bước ở [hướng dẫn cài trên máy tại tiệm](../guides/install-shop-pc.md). Máy cá nhân là máy chủ, đặt tại tiệm; điện thoại vào app qua Wi-Fi của tiệm. Cách làm dưới đây là `[ĐX]`, tính cho máy Windows 11 Home có Docker Desktop.

| Vấn đề | Cách xử lý |
|---|---|
| **HTTPS, không cần tên miền** | Vào app bằng IP nội bộ, ví dụ `https://192.168.1.10`. Cần HTTPS được điện thoại tin cậy thì mới bán ngoại tuyến được. Tạo chứng chỉ nội bộ cho đúng IP đó (ví dụ bằng mkcert), rồi cài **chứng chỉ gốc** lên từng điện thoại một lần. iPhone phải bật thêm mục tin cậy chứng chỉ trong Cài đặt |
| Khoá của chứng chỉ gốc | Ai có khoá này có thể giả mạo website với các điện thoại đã cài. Không gửi khoá cho ai, không đưa vào mã nguồn; chỉ cài chứng chỉ gốc lên điện thoại dùng cho tiệm. Bỏ dùng thì gỡ khỏi điện thoại |
| Chứng chỉ hết hạn hoặc đổi IP | Admin tạo lại chứng chỉ cho máy chủ từ cùng chứng chỉ gốc; điện thoại không phải cài lại chứng chỉ. Đặt lịch nhắc trước 30 ngày |
| Cài app ra màn hình chính | Android có thể chỉ tạo lối tắt khi app ở địa chỉ nội bộ. Thử trên từng loại điện thoại; lối tắt vẫn dùng được nếu đạt NT21 |
| Internet hỏng, Wi-Fi còn | App vẫn chạy bình thường vì vào bằng IP nội bộ, không cần tra tên miền. Bản sao lưu ra ngoài sẽ trễ đến khi có Internet |
| Địa chỉ máy | Đặt IP cố định trong bộ phát Wi-Fi và **không đổi**: đổi IP thì điện thoại coi là app khác, đơn chờ đồng bộ ở địa chỉ cũ không tự chuyển sang. Nối máy với bộ phát bằng dây mạng nếu được |
| Tường lửa | Chỉ mở cổng HTTPS trong mạng riêng. Không mở cổng trên bộ phát ra Internet; không mở cổng cơ sở dữ liệu. Khách dùng Wi-Fi riêng, tách khỏi mạng của tiệm |
| **Máy khởi động lại** | Docker Desktop chỉ chạy **sau khi có người đăng nhập Windows**. Bật "Start Docker Desktop when you sign in", đặt container tự chạy lại. Mở tiệm: đăng nhập Windows, mở app kiểm tra |
| Cập nhật Windows | Đặt giờ hoạt động trùng giờ bán; cập nhật sau giờ đóng cửa |
| Ngủ, tắt máy | Tắt chế độ ngủ khi cắm điện; laptop đặt đóng nắp không ngủ |
| **Máy cũng dùng để lập trình** | Tách hẳn dữ liệu thật và thử: hai bộ Docker Compose, hai cơ sở dữ liệu, cổng và mật khẩu khác nhau. Không sửa app đang bán trong giờ bán; sao lưu trước mỗi lần cập nhật |
| Xem từ ngoài tiệm | Không có. Cần thì admin có thể cài VPN riêng; không mở cổng ra Internet |
| Tốc độ | Đo mục tiêu 11.1 bằng Wi-Fi; đo lại bằng 4G khi lên VPS |

**Danh sách phải đạt trước ngày bán thật đầu tiên:**

- [ ] Có bộ lưu điện cho máy tính và bộ phát Wi-Fi.
- [ ] Ổ đĩa được mã hoá (Windows Home: Device encryption, nếu máy hỗ trợ) và Windows có mật khẩu. Khoá khôi phục cất ngoài máy.
- [ ] Sao lưu ra ngoài máy theo mục 16.5 đang chạy; đã **khôi phục thử lên một máy khác**.
- [ ] Mọi điện thoại bán hàng đã cài chứng chỉ gốc, đưa app ra màn hình chính và đạt NT21.
- [ ] Đã thử: tắt máy chủ, rút Internet, tắt Wi-Fi, khởi động lại máy.
- [ ] Có sổ giấy và người ở tiệm biết cách bật lại máy chủ.
- [ ] Đã xoá dữ liệu thử theo mục 4.7.

### 16.4 Giai đoạn B: VPS hoặc cloud

Cách cài từng bước ở [hướng dẫn cài trên VPS](../guides/install-vps.md). Chưa có tên miền thì dùng IP công cộng của VPS.

Chuyển khi cần xem từ ngoài tiệm, khi máy cá nhân hay gián đoạn, hoặc khi có thêm chi nhánh. Ở giai đoạn này, mất Internet tại tiệm thì điện thoại chuyển sang 4G; vẫn không được thì bán ngoại tuyến.

Cần có: VPS Linux chạy được Docker, tên miền (mua lúc chuyển), chứng chỉ Let's Encrypt tự gia hạn, nơi lưu bản sao lưu **tách khỏi VPS**. Chỉ mở cổng 80, 443 và cổng quản trị; đăng nhập quản trị bằng khoá SSH.

**Các bước chuyển:**

1. Cài VPS và chạy thử với dữ liệu trống.
2. Ngoài giờ bán: mọi điện thoại đồng bộ hết (M25 báo "Mọi đơn đã đồng bộ"), xử lý hết đơn đang nhập, rồi dừng app ở máy cá nhân.
3. Sao lưu cơ sở dữ liệu và ảnh, khôi phục lên VPS.
4. So số hoá đơn, tổng doanh thu và số dư từng quỹ giữa hai nơi. Phải khớp hết.
5. Bật sao lưu ở VPS, thử khôi phục một lần.
6. Mở tên miền mới trên từng điện thoại, đăng nhập, đưa app ra màn hình chính. Sau khi chắc chắn M25 ở app cũ không còn đơn chờ, xoá app cũ và gỡ chứng chỉ gốc.
7. Không bật lại app cũ, để tránh ghi đơn vào hai nơi. Giữ dữ liệu cũ 30 ngày rồi xoá.

**Làm sẵn từ giai đoạn A để chuyển dễ** `[ĐX]`:

- React gọi API bằng đường dẫn tương đối (`/api/...`), không ghi cứng IP hay tên miền.
- Cookie không đặt thuộc tính `Domain`.
- Cùng một bản Docker cho cả hai nơi; chỉ khác file cấu hình và phần cấp chứng chỉ ở máy chủ web.
- Lệnh sao lưu, khôi phục dùng chung; khôi phục thử lên máy khác cũng là tập trước cho việc chuyển.

Cấu hình khác nhau giữa hai giai đoạn (địa chỉ, mật khẩu cơ sở dữ liệu, nơi sao lưu) để trong biến môi trường, không ghi trong mã nguồn.

### 16.5 Thực hiện sao lưu

Áp dụng mục 11.4 cho cả hai giai đoạn khi có dữ liệu thật:

- Lưu trữ WAL (nhật ký thay đổi của PostgreSQL) bằng công cụ như pgBackRest hoặc WAL-G chạy trong container Linux; đặt `archive_timeout` 120 giây để có dư so với mục tiêu 5 phút.
- Giai đoạn A: **không để bản sao lưu duy nhất trên chính máy đó**. Gửi sang kho lưu trữ cloud, hoặc ổ khác luôn kết nối nhưng thêm một bản ở ngoài tiệm mỗi ngày.
- Giai đoạn A mất Internet: bản sao lưu cloud bị trễ, admin nhận cảnh báo từ dịch vụ theo dõi đặt ngoài máy.
- Khoá giải mã bản sao lưu phải cất ở nơi khác với máy chủ. Mất khoá thì không khôi phục được.
- Chỉ có dữ liệu thử thì bản sao lưu mỗi đêm là đủ.

**Bản sao lưu cấp cao nhất tải về** (mục 4.11) `[ĐX]`:

- Mỗi module tự khai báo bảng, bộ đếm và nhật ký của mình; phần chung lo xuất, mã hoá, so và nạp, không biết tên bảng của module. Rửa xe và nhà trọ vẫn không tham chiếu nhau.
- App tự xuất từng bảng của các module được chọn và phần chung nó cần (mục 4.11), trong một transaction chỉ đọc để mọi bảng cùng một thời điểm. File chỉ chứa dữ liệu, không chứa câu lệnh. Danh sách bảng lấy từ model EF, để bảng mới không bị sót; test báo đỏ nếu có bảng chưa thuộc file nào mà cũng chưa ghi là bỏ.
- Mã hoá bằng công cụ có sẵn và được dùng rộng rãi (`gpg`, mã hoá bằng mật khẩu), không tự viết cách mã hoá. Không để mật khẩu trên dòng lệnh.
- Nạp bằng **tài khoản ít quyền của app**, không đưa tài khoản chủ cơ sở dữ liệu vào app đang chạy. Chỉ cấp thêm quyền đặt lại số thứ tự tự tăng. Bảng chỉ thêm vẫn không sửa, xoá được.
- Nạp các bảng theo thứ tự phụ thuộc nhau. Nút trong app và lệnh `import-backup` dùng chung một phần code.
- Cả app có một dãy migration chung, nên phiên bản cấu trúc dữ liệu tính chung hai phần: sau mỗi lần cập nhật app thì tải mới **cả hai phần**.
- Không đưa cả file vào bộ nhớ máy chủ. Chỉ nới giới hạn dung lượng gửi lên cho riêng API nạp, và kiểm tra mật khẩu đăng nhập trước khi nhận file.

### 16.6 Việc của admin

| Khi nào | Việc |
|---|---|
| Hằng ngày | Xem cảnh báo sao lưu và dung lượng ổ đĩa |
| Hằng tháng | Cập nhật bản vá; sao lưu trước khi cập nhật |
| Mỗi 6 tháng | Thử khôi phục, cả từ lớp chính và từ file cấp cao nhất tải về |
| Khi cần | Đặt lại mật khẩu cho chủ tiệm bằng lệnh trên máy chủ sau khi xác minh đúng người; xoá dữ liệu thử theo mục 4.7; nạp bản sao lưu vào máy chủ trống bằng lệnh `import-backup all`, `import-backup car-wash`, `import-backup rental` (mục 4.11), lệnh từ chối khi phần đó đã có dữ liệu hoặc hệ thống có tài khoản không khớp với file |

### 16.7 Ngân sách vận hành

Mục tiêu: **dưới 3.000.000đ/năm** khi thuê cloud. Bảng dưới là ước tính theo giá tham khảo tháng 12/2026, quy đổi giả định 26.500đ/USD, **chưa phải báo giá**.

| Khoản | Giá tham khảo | Một năm |
|---|---|---:|
| VPS 2 vCPU, 2 GB RAM, 40 GB SSD trở lên | Khoảng 6 USD/tháng | 1.908.000đ |
| Tên miền | Gia hạn khoảng 430.000–470.000đ/năm | 470.000đ |
| Nơi lưu bản sao lưu | Một số kho lưu trữ miễn phí 10 GB đầu | 0đ |
| Chứng chỉ HTTPS | Let's Encrypt | 0đ |
| **Tổng, chưa gồm thuế và phí chuyển đổi** | | **2.378.000đ** |

- **Giai đoạn A** (máy tại tiệm): không tốn phí VPS và tên miền; kho sao lưu trong mức miễn phí. Bộ lưu điện mua một lần và tiền điện chưa tính. Bảng trên chỉ áp dụng khi chuyển sang giai đoạn B.
- **Trần giá VPS:** khoảng 210.000đ/tháng **đã gồm thuế**. Gói 8 USD/tháng trở lên sẽ vượt ngân sách.
- Chọn theo **giá gia hạn**, không theo giá năm đầu. Hỏi trước về thuế, vị trí máy chủ và cách thanh toán.
- 2 GB RAM `[ĐX]` là cấu hình khởi điểm; đo theo mục 11.1 trước khi bán thật. Build app ở máy cá nhân, không build trên VPS.
- Theo dõi dung lượng sao lưu; nén và dùng bản tăng dần để ở trong 10 GB. Vượt thì tính thêm phí.
- Ngân sách này không gồm công lập trình và công admin.
- Cơ sở dữ liệu chạy chung VPS. Chưa tính dịch vụ cơ sở dữ liệu thuê riêng hoặc máy dự phòng.
