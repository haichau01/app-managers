# Phần 5: Vận hành, kế hoạch và đối chiếu (mục 11–15)

[Mục lục](README.md) · Phần trước: [Dữ liệu và báo cáo](04-data-and-reports.md) · Phần sau: [Công nghệ và triển khai](06-technology-and-deployment.md)

---

## 11. Yêu cầu phi chức năng `[ĐX]`

Đây là các yêu cầu về chất lượng vận hành, không phải tính năng. Các con số là mục tiêu để nghiệm thu, có thể điều chỉnh khi chốt máy chủ và ngân sách.

### 11.1 Tốc độ

Đo trên điện thoại Android tầm trung, mạng 4G ổn định, dữ liệu thử 50.000 hoá đơn.

| Việc | Mục tiêu |
|---|---|
| Mở lại app đã cài | Dùng được trong 3 giây |
| Bấm + thêm hàng hoá, đổi số lượng | Phản hồi trong 0,1 giây |
| Hoàn tất thanh toán | Trong 2 giây |
| Mở danh sách đơn, sổ quỹ hôm nay | Trong 2 giây |
| Báo cáo một tháng | Trong 3 giây |
| Xuất file một năm | Trong 30 giây |

### 11.2 Thiết bị

Hai phiên bản lớn mới nhất của Chrome, Edge và Safari; Android 10 và iOS 16 trở lên.

### 11.3 Bảo mật

- Kết nối luôn được mã hoá (HTTPS).
- Mật khẩu lưu dạng không đọc ngược lại được; không ghi mật khẩu vào nhật ký.
- Kiểm tra quyền ở máy chủ cho mọi yêu cầu.
- Tự đăng xuất sau 30 ngày không dùng. Đổi mật khẩu hoặc khoá người dùng thì đăng xuất mọi thiết bị của người đó.
- Đổi mật khẩu mà nhập sai mật khẩu hiện tại thì tính vào số lần sai của M01: sai 5 lần liên tiếp thì khoá 15 phút.
- Một địa chỉ thử đăng nhập quá 10 lần trong 15 phút với **cùng một tên đăng nhập**, hoặc đổi mật khẩu quá 10 lần với cùng một tài khoản, thì máy chủ tạm chặn địa chỉ đó với tên đó. Mọi lần thử từ một địa chỉ cộng lại quá 60 lần trong 15 phút thì chặn cả địa chỉ, để không ai làm máy chủ chậm. Chia theo cả tên vì máy chủ có thể thấy mọi điện thoại của tiệm chung một địa chỉ (Docker Desktop, VPS): chỉ chia theo địa chỉ thì một người trong Wi-Fi tiệm chặn được việc đăng nhập của cả tiệm.
- Số tài khoản chỉ hiện 3 số cuối, trừ form sửa của chủ tiệm.
- Tên, số điện thoại và biển số khách là thông tin cá nhân: chỉ dùng để phục vụ đơn hàng và chỉ người đăng nhập mới xem được.
- Bản sao lưu tải về (mục 4.11) chứa toàn bộ dữ liệu của phần được chọn, nên luôn mã hoá trước khi rời máy chủ. Mật khẩu file không lưu ở máy chủ, không ghi log, không ghi nhật ký. File và dữ liệu chưa mã hoá không để lại trên máy chủ. File nạp vào chỉ được đọc như dữ liệu, không chạy lệnh nào trong đó.

### 11.4 Sao lưu

Yêu cầu: sao lưu dày hơn mỗi ngày, 2 giờ một lần hoặc tốt hơn (X13). Cách chọn:

| Lớp | Cách làm | Mất tối đa | Nguồn |
|---|---|---|---|
| Chính | **Sao lưu liên tục**: ngoài bản đầy đủ mỗi đêm, máy chủ gửi các thay đổi mới sang nơi lưu riêng, chậm nhất 5 phút một lần. Khôi phục được về một thời điểm bất kỳ trong 7 ngày gần nhất | 5 phút | `[ĐX]` |
| Phụ | **Cấp cao nhất tự tải** file về máy cá nhân, cả hai phần hoặc từng phần, mỗi tuần hoặc khi cần (mục 4.11). Dùng khi lớp chính cũng hỏng hoặc mất khoá. Không thay lớp chính | Từ lần tải gần nhất, có thể cả tuần | `[YC]` |
| Mức tối thiểu | Nếu máy chủ được chọn không hỗ trợ sao lưu liên tục: sao lưu đầy đủ 2 giờ một lần, cả ngày đêm, giữ các bản này 7 ngày | 2 giờ | `[YC]` |

- Cả hai cách: giữ bản đầy đủ mỗi đêm trong 30 ngày; mọi bản được mã hoá và lưu tách khỏi máy chủ chính.
- Sao lưu lỗi hoặc trễ quá 15 phút (cách 2 giờ: trễ quá 3 giờ) thì tự báo cho người vận hành.
- Ảnh hàng hoá sao lưu mỗi đêm.
- Lập trình viên: dùng tính năng khôi phục theo thời điểm (point-in-time recovery) của cơ sở dữ liệu. Đây là **tiêu chí bắt buộc xem xét khi chọn máy chủ** (mục 16.4, 16.5); báo chi phí cho chủ tiệm trước khi chốt.
- Thử khôi phục trước khi dùng thật và mỗi 6 tháng.
- Sự cố nặng: mất tối đa dữ liệu 5 phút (mức tối thiểu: 2 giờ), khôi phục trong 8 giờ làm việc. Sau khi khôi phục, làm theo trường hợp 28 ở mục 12.

### 11.5 Nhật ký

| Nhóm | Việc được ghi |
|---|---|
| Đơn hàng | Lưu tạm, sửa đơn lưu tạm, thanh toán, huỷ |
| Hàng hoá | Thêm, đổi giá, đổi tên, đổi danh mục, ngừng bán |
| Quỹ | Tạo và huỷ phiếu, chuyển quỹ, sửa số dư ban đầu, thêm và ngừng dùng tài khoản, hình thức thanh toán |
| Khách, công nợ | Thêm, sửa, ngừng dùng khách; bật, tắt "Cho phép nợ"; ghi nợ; thu nợ; huỷ phiếu thu nợ |
| Kho | Bật, tắt theo dõi; nhập hàng, tồn ban đầu, kiểm kho; huỷ phiếu nhập |
| Đơn ngoại tuyến | Giá khác giá hiện tại; đơn vào Chờ xử lý; gửi hộ; Ghi thành hoá đơn kèm phần lệch tiền; Bỏ kèm lý do |
| Người dùng | Đăng nhập, sai mật khẩu nhiều lần, thêm, khoá, đặt lại mật khẩu |
| Báo cáo | Xuất file |
| Sao lưu | Tải bản sao lưu; nạp bản sao lưu kèm giờ tạo file và số bản ghi đã thêm, cập nhật; lần nạp bị từ chối kèm lý do. Ghi ở nhật ký chung (xem ở M20), mỗi phần một dòng, vì nhật ký phòng trọ phải gắn với một khu |

`[YC]` **Chỉ cấp cao nhất xem được nhật ký**, cả rửa xe và phòng trọ. Chủ tiệm, quản lý khu, thu ngân không thấy; máy chủ từ chối.

Nhật ký giữ ít nhất 24 tháng. Đơn hàng và giao dịch quỹ không tự xoá, trừ mục đã vào Thùng rác đủ 30 ngày (mục 4.12).

---

## 12. Trường hợp đặc biệt và cách xử lý lỗi

| # | Trường hợp | Cách xử lý |
|---|---|---|
| 1 | Bấm Hoàn tất nhiều lần | Nút khoá ngay; máy chủ nhận ra cùng mã lần thanh toán, chỉ tạo 1 hoá đơn |
| 2 | Mất mạng ngay sau khi bấm Hoàn tất | Báo "Đang kiểm tra kết quả, đừng thu tiền lần nữa". Có mạng lại thì tự hỏi máy chủ: đã lưu → M07; chưa lưu → gửi lại với cùng mã lần thanh toán. Sau 15 giây chưa có kết nối: chuyển sang chờ đồng bộ, vẫn cùng mã. Đơn có ghi nợ: xem trường hợp 37 |
| 3 | Mất mạng khi đang nhập đơn | Nhập tiếp và thu đủ tiền được, đơn chờ đồng bộ. Chưa lưu tạm lên máy chủ và chưa ghi nợ được |
| 4 | Xoá dữ liệu trình duyệt, mất điện thoại | Đơn chưa lưu tạm và **đơn chờ đồng bộ bị mất**. Nhập lại theo tiền đếm được, sao kê và sổ giấy. Đơn đã lên máy chủ vẫn còn |
| 5 | Hai máy cùng sửa một đơn lưu tạm | Người lưu sau nhận thông báo và phải tải lại; không ghi đè âm thầm |
| 6 | Một máy thanh toán, máy kia huỷ cùng đơn | Việc đến máy chủ trước được thực hiện; việc sau báo trạng thái mới |
| 7 | Giá đổi khi đơn đang lưu tạm | Giữ giá cũ của dòng đã thêm. Bấm + thêm cùng hàng hoá thì tăng số lượng theo giá cũ; muốn giá mới thì xoá dòng và thêm lại |
| 8 | Hàng hoá ngừng bán khi đang có trong đơn | Vẫn bán được ở đơn đó |
| 9 | Hình thức hoặc tài khoản bị ngừng dùng khi đang thanh toán | Báo chọn lại; không hoàn tất |
| 10 | Huỷ hoá đơn có tài khoản đã ngừng dùng | Vẫn ghi phiếu chi vào tài khoản đó |
| 11 | Giảm giá cả đơn lớn hơn tổng sau khi bớt hàng | Báo đỏ, yêu cầu sửa giảm giá |
| 12 | Đơn 0đ | Hoàn tất được, không có phiếu thu |
| 13 | Thanh toán lúc gần nửa đêm | Theo giờ máy chủ lúc hoàn tất. Sau 00:00 là doanh thu ngày mới |
| 14 | Thu ngân mở app qua nửa đêm | Danh sách tự chuyển sang ngày mới khi tải lại; đơn đang chờ vẫn còn |
| 15 | Giờ điện thoại sai | Có mạng: không ảnh hưởng. Ngoại tuyến: app chỉnh theo độ lệch đã đo; đổi giờ trong lúc ngoại tuyến mà ra giờ vô lý thì đơn vào Chờ xử lý |
| 16 | Chuyển khoản nhầm số tiền | Nhận thiếu: thu phần còn lại bằng khoản khác. Nhận dư: app ghi đúng số phải thu; phần dư trả lại khách ngoài app, hoặc ghi một phiếu thu khác và một phiếu chi khi trả lại |
| 17 | App không biết tiền chuyển khoản đã về hay chưa | Thu ngân tự kiểm tra trước khi bấm Hoàn tất. App không kết nối ngân hàng |
| 18 | Tiền đếm được lệch so với app | Chủ tiệm tạo phiếu thu hoặc chi với lý do "Điều chỉnh kiểm quỹ" |
| 19 | Khách trả tiền cà phê chung với rửa xe | Chỉ nhập phần rửa xe. Phần cà phê thu và giữ riêng, không ghi vào quỹ này |
| 20 | Phụ thu quên nhập nội dung | Vẫn cho lưu; hoá đơn hiện "Công việc phát sinh" |
| 21 | Huỷ phiếu đã có trong báo cáo từng xuất | Báo cáo xuất lại sẽ khác; đối chiếu bằng thời điểm lập và nhật ký |
| 22 | Tên danh mục đổi giữa kỳ | Một dòng theo mã, hiện tên ở lần bán cuối trong kỳ |
| 23 | Phiên đăng nhập hết hạn khi đang nhập đơn | Yêu cầu đăng nhập lại; cùng người dùng thì giữ nguyên đơn |
| 24 | Đổi người dùng trên cùng điện thoại | Đơn chưa lưu của người trước không hiện cho người sau; hiện lại khi người đó đăng nhập. Áp dụng khi phiên hết hạn hoặc bị khoá; chủ động đăng xuất thì phải Lưu tạm hoặc Bỏ đơn trước (mục 3.3) |
| 25 | Hai máy cùng thanh toán một đơn lưu tạm | Máy đến trước tạo hoá đơn. Máy sau báo "Đơn đã được thu tiền trên máy khác", không thu thêm. Nếu đã lỡ cầm tiền thì trả lại khách |
| 26 | Nhập sai hoá đơn của ngày trước | Huỷ và tạo lại; doanh thu chuyển sang ngày thanh toán lại, app báo trước khi xác nhận |
| 27 | Xoá dữ liệu thử | Người vận hành làm một lần trước khi dùng thật, theo mục 4.7 |
| 28 | Khôi phục dữ liệu sau sự cố | Người vận hành báo thời điểm dữ liệu dừng lại. Chủ tiệm đối chiếu đơn, tiền mặt và sao kê tài khoản từ thời điểm đó, rồi nhập lại đơn bị thiếu. Nếu nhập lại sang ngày khác, doanh thu tính vào ngày nhập lại |
| 29 | Hai máy cùng thu nợ một khách | Máy sau bị kiểm tra lại số nợ; vượt thì từ chối và tải lại |
| 30 | Hai máy cùng bán món cuối cùng | Cả hai đơn hoàn tất, tồn âm; màn hình cảnh báo |
| 31 | Huỷ và tạo lại hoá đơn đã thu nợ | Hoàn mọi khoản đã thu theo sổ, kho cộng lại. Đơn mới nhập lại tổng số tiền khách thực đã trả, phần thiếu ghi nợ |
| 32 | Khách xin nợ, chủ tiệm vắng mặt | Khách chưa được phép nợ thì để đơn lưu tạm, hoặc chủ tiệm bật "Cho phép nợ" từ điện thoại |
| 33 | Khách không trả được nợ | Bản đầu không có xoá nợ; để nguyên và ghi chú ngoài app |
| 34 | Hai máy ngoại tuyến cùng thu một đơn lưu tạm | Đơn đồng bộ sau vào Chờ xử lý. Chủ tiệm hỏi lại hai người bán: thu hai lần thì trả lại khách rồi Bỏ |
| 35 | Máy chủ hỏng hẳn khi đang bán | Bán ngoại tuyến, không xoá app. Admin khôi phục theo mục 11.4 rồi các máy đồng bộ; đơn trong khoảng dữ liệu bị mất xử lý theo trường hợp 28 |
| 36 | Máy cá nhân khởi động lại ban đêm | Admin hoặc người mở tiệm kiểm tra app trước giờ bán; xem mục 16.3 |
| 37 | Mất mạng khi đang gửi đơn có ghi nợ | Đơn Chờ xác nhận, bị khoá; có mạng thì tự hỏi lại với cùng mã (mục 4.3). Máy chủ hỏng lâu thì ghi thêm vào sổ giấy |
| 38 | Người bán bị khoá khi điện thoại còn đơn chờ | Không xoá app. Chủ tiệm đăng nhập trên máy đó, bấm Gửi hộ, rồi xử lý ở tab Chờ xử lý (mục 4.10) |
| 39 | Đơn vướng có số tiền thu khác số máy chủ tính | Thu dư: phần dư ghi thu khác. Thu thiếu: ghi thêm giảm giá cả đơn (mục 4.10) |
| 40 | Huỷ hoá đơn bán trước khi bật theo dõi kho | Hoàn tiền như thường, không cộng kho (mục 6.6) |
| 41 | Cúp điện, bán bằng giấy | Có điện lại thì chờ đồng bộ xong rồi nhập tay từng đơn, ghi mã HD lên giấy; theo mục 4.10 |
| 42 | Phiếu thu nợ, phiếu kho, phiếu thu/chi gửi đi bị treo; người dùng sửa số tiền rồi bấm Lưu lại | Máy chủ nhận ra cùng mã chống trùng mà khác nội dung: từ chối, báo "Phiếu này đã được ghi với số tiền khác" và nút **Xem phiếu**. Muốn ghi phiếu khác thì tạo phiếu mới. Vì sao: tránh người dùng tưởng đã ghi số mới trong khi máy chủ giữ số cũ. |
| 43 | Hai máy cùng huỷ một phiếu nhập, phiếu thu nợ hoặc phiếu thu/chi | Máy đến trước huỷ; máy sau báo "Phiếu đã được huỷ", không trừ kho, không hoàn tiền thêm. Huỷ phiếu thu nợ cùng lúc huỷ hoá đơn có phiếu đó: xét lần lượt theo quy tắc 4 mục 6.5. Vì sao: tránh trừ kho hai lần hoặc hoàn tiền sai. |
| 44 | Hai chủ tiệm khoá nhau cùng lúc | Máy chủ xét lần lượt; việc làm còn 0 chủ tiệm thì bị từ chối (mục 2.1) |
| 45 | Đơn ngoại tuyến bán trước ngày bắt đầu của quỹ | Vào Chờ xử lý, vì tiền đã nằm trong số dư ban đầu. Muốn ghi: ở M13 đổi ngày bắt đầu về ngày bán và sửa số dư ban đầu về số tiền có trước khi bán đơn đó, rồi bấm Ghi thành hoá đơn |
| 46 | File sao lưu và hệ thống rẽ nhánh | App không nạp, hiện mã đơn, mã phiếu khác nhau. Người vận hành chọn một bên làm chính; muốn lấy file thì nạp file vào cơ sở dữ liệu **mới, trống** (tải và nạp cả file mới nhất của phần kia) và giữ lại cơ sở dữ liệu cũ để đối chiếu. Phần chỉ có ở bên kia nhập tay như trường hợp 28 |
| 47 | File sao lưu khác phiên bản cấu trúc dữ liệu | Nạp vào cơ sở dữ liệu trống bằng đúng bản app ghi trong file, rồi mới cập nhật app và chạy migration. Vì vậy giữ image các bản app cũ, và tải bản sao lưu mới sau mỗi lần cập nhật app |
| 48 | Quên mật khẩu file sao lưu | Không mở được file. Tải bản mới khi hệ thống còn chạy; hệ thống đã hỏng thì dùng lớp sao lưu chính |

---

## 13. Kế hoạch theo giai đoạn

### 13.1 Bản đầu

Giai đoạn 0–4 và phòng trọ (mục 17.10) đã có đủ code. Giai đoạn 5, 6 là việc cài đặt và dùng thật. Kết quả kiểm thử ở [biên bản nghiệm thu](../acceptance/acceptance-report.md).

| Giai đoạn | Nội dung | Xong khi |
|---|---|---|
| 0. Chốt | Thiết kế giao diện M03–M06 và thử với người bán hàng | Chủ tiệm duyệt giao diện |
| 1. Nền tảng | Đăng nhập, phân quyền, danh mục, hàng hoá, cài đặt (F01–F08, F36, F37, F39) | Tạo được 8 danh mục và hàng hoá mẫu ở M10, M11; TC F01, TC F37; TC F02 với các màn đã có |
| 2. Bán hàng | Tạo đơn, lưu tạm, hình thức và tài khoản nhận tiền (form ở M13, chưa gồm số dư), thanh toán, danh sách, huỷ đơn (F09–F24, F26, F38, F40) | NT01, NT02, NT03, NT04, NT08, NT11, NT13, NT14; TC F03, F06, F07, F09, F17 |
| 3. Quỹ, nợ, kho | Sổ quỹ, phiếu, chuyển quỹ, số dư ban đầu (F25, F27, F28, F34); khách nợ (F41, F42, phần xem của F43); kho (F44–F46). Xuất file làm ở giai đoạn 4 | NT07 phần số trên màn hình, NT09, NT12, NT16, NT17, NT19, NT26; phần tồn và giá vốn của NT18 |
| 4. Báo cáo, ngoại tuyến | Báo cáo 3 cấp, lợi nhuận, xuất, in, tổng quan (F30–F33, F35, F47); xuất báo cáo quỹ và công nợ (F29, F43); bán khi mất mạng (F48, F49) | NT05, NT06, NT07 phần file xuất, NT10, NT15, NT18, NT20, NT21, NT22, NT23, NT24, NT25 |
| 5. Dùng thật trên máy cá nhân | Tải và nạp bản sao lưu (F50, F51). Đạt danh sách ở mục 16.3. Xoá dữ liệu thử (mục 4.7); nhập giá thật và số dư thật; dùng song song với cách cũ ít nhất 7 ngày | NT27, NT28, NT29, NT30, NT31; 7 ngày liên tiếp khớp doanh thu và quỹ |
| 6. Lên VPS hoặc cloud (khi cần) | Cài theo mục 16.4 khi cần xem từ ngoài tiệm, khi máy cá nhân hay gián đoạn, hoặc khi có thêm chi nhánh | Số liệu hai nơi khớp; mọi điện thoại dùng địa chỉ mới |

Bộ chọn thời gian (F34) làm bản đơn giản từ giai đoạn 2 để M08 dùng được. Tiêu chí F02 và F36 được kiểm tra lại ở mỗi giai đoạn, khi có thêm màn và việc cần ghi. Cơ sở dữ liệu tạo đủ bảng cho danh mục con, công nợ và kho **ngay từ giai đoạn 1**, dù màn hình làm sau.

### 13.2 Bản sau

Ý tưởng chưa làm, chưa thiết kế chi tiết.

| Ý tưởng | Nguồn |
|---|---|
| Quản lý cà phê, quỹ và báo cáo tách riêng | Chủ tiệm nêu (A1) |
| Bán thiết bị gia dụng | Chủ tiệm nêu (A1) |
| Chuyển dữ liệu cũ từ Excel hoặc hoá đơn | Chủ tiệm nêu (A4) |
| In hoá đơn, mã QR chuyển khoản | Q12 `[ĐX]` |
| Nợ nhà cung cấp, định mức vật tư cho dịch vụ, cảnh báo sắp hết hàng | `[ĐX]` |
| Trả hàng từng phần | Q9 `[ĐX]` |
| Hạn mức nợ, nhắc nợ, xoá nợ khó đòi | `[ĐX]` |
| Hoá đơn điện tử | Q14 `[ĐX]` |
| Ghi nợ và thu nợ khi mất mạng | `[ĐX]` |
| Sơ đồ khoang rửa | Q5 `[ĐX]` |
| Lịch sử rửa xe theo biển số | `[ĐX]` |
| Giới hạn mức giảm giá của thu ngân | `[ĐX]` |
| Kiểm quỹ cuối ca | `[ĐX]` |

---

## 14. Bảng đối chiếu

NT01–NT32 nằm ở mục 5.9. "TC Fxx" nghĩa là dùng tiêu chí ghi ngay ở dòng yêu cầu đó.

| Yêu cầu | Màn hình | Dữ liệu | Nghiệm thu |
|---|---|---|---|
| [F01](02-requirements-and-calculations.md#51-tài-khoản-và-phân-quyền) Đăng nhập | [M01](03-screens-and-ui.md#m01-đăng-nhập), [M20](03-screens-and-ui.md#m20-cài-đặt) | nguoi_dung, phien_dang_nhap | TC [F01](02-requirements-and-calculations.md#51-tài-khoản-và-phân-quyền) |
| [F02](02-requirements-and-calculations.md#51-tài-khoản-và-phân-quyền) Phân quyền | Tất cả | nguoi_dung | TC [F02](02-requirements-and-calculations.md#51-tài-khoản-và-phân-quyền) |
| [F03](02-requirements-and-calculations.md#52-danh-mục-và-hàng-hoádịch-vụ) Tạo danh mục | [M10](03-screens-and-ui.md#m10-quản-lý-danh-mục), [M03](03-screens-and-ui.md#m03-tạo-đơn-chọn-hàng-hoádịch-vụ) | thu_muc | [NT01](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F04](02-requirements-and-calculations.md#52-danh-mục-và-hàng-hoádịch-vụ) Sửa, ẩn danh mục | [M10](03-screens-and-ui.md#m10-quản-lý-danh-mục) | thu_muc | TC [F04](02-requirements-and-calculations.md#52-danh-mục-và-hàng-hoádịch-vụ), [NT10](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F05](02-requirements-and-calculations.md#52-danh-mục-và-hàng-hoádịch-vụ) Thêm hàng hoá | [M11](03-screens-and-ui.md#m11-danh-sách-hàng-hoá-và-form-thêmsửa) | san_pham | [NT01](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F06](02-requirements-and-calculations.md#52-danh-mục-và-hàng-hoádịch-vụ) Thông tin hàng hoá | [M11](03-screens-and-ui.md#m11-danh-sách-hàng-hoá-và-form-thêmsửa) | san_pham | TC [F06](02-requirements-and-calculations.md#52-danh-mục-và-hàng-hoádịch-vụ) |
| [F07](02-requirements-and-calculations.md#52-danh-mục-và-hàng-hoádịch-vụ) Công tắc số lượng lẻ | [M11](03-screens-and-ui.md#m11-danh-sách-hàng-hoá-và-form-thêmsửa), [M05](03-screens-and-ui.md#m05-sửa-dòng-hàng) | san_pham | [NT02](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), TC [F07](02-requirements-and-calculations.md#52-danh-mục-và-hàng-hoádịch-vụ) |
| [F08](02-requirements-and-calculations.md#52-danh-mục-và-hàng-hoádịch-vụ) Phụ thu | [M11](03-screens-and-ui.md#m11-danh-sách-hàng-hoá-và-form-thêmsửa), [M05](03-screens-and-ui.md#m05-sửa-dòng-hàng) | san_pham, dong_don_hang | [NT11](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F09](02-requirements-and-calculations.md#52-danh-mục-và-hàng-hoádịch-vụ) Quản lý từ màn tạo đơn | [M03](03-screens-and-ui.md#m03-tạo-đơn-chọn-hàng-hoádịch-vụ), [M10](03-screens-and-ui.md#m10-quản-lý-danh-mục), [M11](03-screens-and-ui.md#m11-danh-sách-hàng-hoá-và-form-thêmsửa) | thu_muc, san_pham | TC [F09](02-requirements-and-calculations.md#52-danh-mục-và-hàng-hoádịch-vụ) |
| [F10](02-requirements-and-calculations.md#53-tạo-đơn-hàng) Menu chọn hàng | [M02](03-screens-and-ui.md#m02-tổng-quan), [M03](03-screens-and-ui.md#m03-tạo-đơn-chọn-hàng-hoádịch-vụ) | thu_muc, san_pham | [NT01](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), TC [F10](02-requirements-and-calculations.md#53-tạo-đơn-hàng) |
| [F11](02-requirements-and-calculations.md#53-tạo-đơn-hàng) Giảm giá dòng | [M04](03-screens-and-ui.md#m04-giỏ-hàngchi-tiết-đơn-đang-tạo), [M05](03-screens-and-ui.md#m05-sửa-dòng-hàng) | dong_don_hang | [NT03](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT04](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F12](02-requirements-and-calculations.md#53-tạo-đơn-hàng) Nhập số lượng lẻ | [M05](03-screens-and-ui.md#m05-sửa-dòng-hàng) | dong_don_hang | [NT02](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F13](02-requirements-and-calculations.md#53-tạo-đơn-hàng) Ghi chú, giảm cả đơn, khách | [M04](03-screens-and-ui.md#m04-giỏ-hàngchi-tiết-đơn-đang-tạo), [M05](03-screens-and-ui.md#m05-sửa-dòng-hàng) | don_hang, dong_don_hang | [NT04](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), TC [F13](02-requirements-and-calculations.md#53-tạo-đơn-hàng) |
| [F14](02-requirements-and-calculations.md#53-tạo-đơn-hàng) Lưu tạm | [M04](03-screens-and-ui.md#m04-giỏ-hàngchi-tiết-đơn-đang-tạo), [M08](03-screens-and-ui.md#m08-danh-sách-đơn-hàng) | don_hang | TC [F14](02-requirements-and-calculations.md#53-tạo-đơn-hàng) |
| [F15](02-requirements-and-calculations.md#53-tạo-đơn-hàng) Mã tự sinh | [M04](03-screens-and-ui.md#m04-giỏ-hàngchi-tiết-đơn-đang-tạo), [M07](03-screens-and-ui.md#m07-thanh-toán-thành-công), [M09](03-screens-and-ui.md#m09-chi-tiết-đơn-và-huỷ-đơn) | don_hang | TC [F15](02-requirements-and-calculations.md#53-tạo-đơn-hàng) |
| [F16](02-requirements-and-calculations.md#54-thanh-toán) Tiền mặt, chuyển khoản | [M06](03-screens-and-ui.md#m06-thanh-toán) | khoan_thanh_toan, quy | [NT04](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F17](02-requirements-and-calculations.md#54-thanh-toán) Tự tạo hình thức, tài khoản | [M13](03-screens-and-ui.md#m13-chi-tiết-quỹ-và-tài-khoản), [M20](03-screens-and-ui.md#m20-cài-đặt) | hinh_thuc_thanh_toan, quy | TC [F17](02-requirements-and-calculations.md#54-thanh-toán) |
| [F18](02-requirements-and-calculations.md#54-thanh-toán) Trả kết hợp | [M06](03-screens-and-ui.md#m06-thanh-toán) | khoan_thanh_toan | [NT04](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F19](02-requirements-and-calculations.md#54-thanh-toán) Tiền thối | [M06](03-screens-and-ui.md#m06-thanh-toán), [M07](03-screens-and-ui.md#m07-thanh-toán-thành-công) | don_hang, khoan_thanh_toan | TC [F19](02-requirements-and-calculations.md#54-thanh-toán) |
| [F20](02-requirements-and-calculations.md#54-thanh-toán) Chống trùng | [M06](03-screens-and-ui.md#m06-thanh-toán) | don_hang | TC [F20](02-requirements-and-calculations.md#54-thanh-toán), [NT14](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F21](02-requirements-and-calculations.md#55-danh-sách-đơn-hàng) Danh sách, tổng doanh thu | [M08](03-screens-and-ui.md#m08-danh-sách-đơn-hàng), [M18](03-screens-and-ui.md#m18-bộ-chọn-thời-gian) | don_hang | [NT05](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT08](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F22](02-requirements-and-calculations.md#55-danh-sách-đơn-hàng) Tìm, lọc | [M08](03-screens-and-ui.md#m08-danh-sách-đơn-hàng) | don_hang, khoan_thanh_toan | TC [F22](02-requirements-and-calculations.md#55-danh-sách-đơn-hàng) |
| [F23](02-requirements-and-calculations.md#55-danh-sách-đơn-hàng) Chi tiết đơn | [M09](03-screens-and-ui.md#m09-chi-tiết-đơn-và-huỷ-đơn) | don_hang, dong_don_hang, nhat_ky | [NT04](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F24](02-requirements-and-calculations.md#55-danh-sách-đơn-hàng) Huỷ đơn, huỷ và tạo lại | [M09](03-screens-and-ui.md#m09-chi-tiết-đơn-và-huỷ-đơn), [M04](03-screens-and-ui.md#m04-giỏ-hàngchi-tiết-đơn-đang-tạo) | don_hang, giao_dich_quy | [NT09](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT13](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F25](02-requirements-and-calculations.md#56-sổ-quỹ) Sổ quỹ 3 tab | [M12](03-screens-and-ui.md#m12-sổ-quỹ-3-tab), [M13](03-screens-and-ui.md#m13-chi-tiết-quỹ-và-tài-khoản) | quy, giao_dich_quy | [NT07](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F26](02-requirements-and-calculations.md#56-sổ-quỹ) Phiếu thu tự động | [M09](03-screens-and-ui.md#m09-chi-tiết-đơn-và-huỷ-đơn), [M12](03-screens-and-ui.md#m12-sổ-quỹ-3-tab) | giao_dich_quy | TC [F26](02-requirements-and-calculations.md#56-sổ-quỹ) |
| [F27](02-requirements-and-calculations.md#56-sổ-quỹ) Phiếu thủ công | [M14](03-screens-and-ui.md#m14-tạo-phiếu-thuchichuyển-quỹ) | giao_dich_quy | TC [F27](02-requirements-and-calculations.md#56-sổ-quỹ), [NT19](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F28](02-requirements-and-calculations.md#56-sổ-quỹ) Số dư ban đầu, chuyển quỹ | [M13](03-screens-and-ui.md#m13-chi-tiết-quỹ-và-tài-khoản), [M14](03-screens-and-ui.md#m14-tạo-phiếu-thuchichuyển-quỹ) | quy, giao_dich_quy | [NT12](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT19](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F29](02-requirements-and-calculations.md#56-sổ-quỹ) Xuất báo cáo quỹ | [M19](03-screens-and-ui.md#m19-xuất-báo-cáo) | quy, giao_dich_quy | [NT07](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F30](02-requirements-and-calculations.md#57-báo-cáo-thời-gian-xuất-file) Báo cáo theo danh mục | [M15](03-screens-and-ui.md#m15-báo-cáo-theo-danh-mục-cấp-1) | dong_don_hang | [NT05](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT06](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT10](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F31](02-requirements-and-calculations.md#57-báo-cáo-thời-gian-xuất-file) Báo cáo theo hàng hoá | [M16](03-screens-and-ui.md#m16-báo-cáo-theo-hàng-hoá-cấp-2) | dong_don_hang | [NT05](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT06](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT10](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F32](02-requirements-and-calculations.md#57-báo-cáo-thời-gian-xuất-file) Hoá đơn của hàng hoá | [M17](03-screens-and-ui.md#m17-các-hoá-đơn-chứa-một-hàng-hoá-cấp-3), [M09](03-screens-and-ui.md#m09-chi-tiết-đơn-và-huỷ-đơn) | dong_don_hang, don_hang | [NT06](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F33](02-requirements-and-calculations.md#57-báo-cáo-thời-gian-xuất-file) Xuất, in doanh thu | [M19](03-screens-and-ui.md#m19-xuất-báo-cáo) | dong_don_hang | TC [F33](02-requirements-and-calculations.md#57-báo-cáo-thời-gian-xuất-file) |
| [F34](02-requirements-and-calculations.md#57-báo-cáo-thời-gian-xuất-file) Chọn thời gian | [M18](03-screens-and-ui.md#m18-bộ-chọn-thời-gian) | – | [NT06](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT08](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F35](02-requirements-and-calculations.md#58-chung) Tổng quan | [M02](03-screens-and-ui.md#m02-tổng-quan) | don_hang | TC [F35](02-requirements-and-calculations.md#58-chung) |
| [F36](02-requirements-and-calculations.md#58-chung) Nhật ký | [M09](03-screens-and-ui.md#m09-chi-tiết-đơn-và-huỷ-đơn), [M20](03-screens-and-ui.md#m20-cài-đặt) | nhat_ky | TC [F36](02-requirements-and-calculations.md#58-chung) |
| [F37](02-requirements-and-calculations.md#58-chung) Cài đặt, người dùng | [M20](03-screens-and-ui.md#m20-cài-đặt) | cai_dat_tiem, nguoi_dung, phien_dang_nhap | TC [F37](02-requirements-and-calculations.md#58-chung) |
| [F38](02-requirements-and-calculations.md#58-chung) Mất mạng | [M03](03-screens-and-ui.md#m03-tạo-đơn-chọn-hàng-hoádịch-vụ)–[M06](03-screens-and-ui.md#m06-thanh-toán) | Lưu trên máy | TC [F38](02-requirements-and-calculations.md#58-chung) |
| [F39](02-requirements-and-calculations.md#510-danh-mục-con-công-nợ-kho) Danh mục con | [M10](03-screens-and-ui.md#m10-quản-lý-danh-mục), [M03](03-screens-and-ui.md#m03-tạo-đơn-chọn-hàng-hoádịch-vụ), [M15](03-screens-and-ui.md#m15-báo-cáo-theo-danh-mục-cấp-1) | thu_muc, dong_don_hang | [NT15](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F40](02-requirements-and-calculations.md#510-danh-mục-con-công-nợ-kho) Khách hàng | [M21](03-screens-and-ui.md#m21-khách-hàng-và-công-nợ), [M06](03-screens-and-ui.md#m06-thanh-toán) | khach_hang | TC [F40](02-requirements-and-calculations.md#510-danh-mục-con-công-nợ-kho) |
| [F41](02-requirements-and-calculations.md#510-danh-mục-con-công-nợ-kho) Ghi nợ | [M06](03-screens-and-ui.md#m06-thanh-toán), [M09](03-screens-and-ui.md#m09-chi-tiết-đơn-và-huỷ-đơn) | don_hang, khach_hang | [NT16](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT17](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F42](02-requirements-and-calculations.md#510-danh-mục-con-công-nợ-kho) Thu nợ | [M22](03-screens-and-ui.md#m22-thu-nợ) | phieu_thu_no, phan_bo_thu_no, giao_dich_quy | [NT16](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT19](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F43](02-requirements-and-calculations.md#510-danh-mục-con-công-nợ-kho) Báo cáo công nợ | [M21](03-screens-and-ui.md#m21-khách-hàng-và-công-nợ), [M19](03-screens-and-ui.md#m19-xuất-báo-cáo) | don_hang, phan_bo_thu_no | TC [F43](02-requirements-and-calculations.md#510-danh-mục-con-công-nợ-kho) |
| [F44](02-requirements-and-calculations.md#510-danh-mục-con-công-nợ-kho) Tồn kho | [M23](03-screens-and-ui.md#m23-tồn-kho), [M03](03-screens-and-ui.md#m03-tạo-đơn-chọn-hàng-hoádịch-vụ) | san_pham, bien_dong_kho | [NT18](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT26](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F45](02-requirements-and-calculations.md#510-danh-mục-con-công-nợ-kho) Nhập hàng | [M24](03-screens-and-ui.md#m24-phiếu-nhập-hàng-kiểm-kho-tồn-ban-đầu) | phieu_kho, dong_phieu_kho, giao_dich_quy | [NT18](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT19](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F46](02-requirements-and-calculations.md#510-danh-mục-con-công-nợ-kho) Tồn ban đầu, kiểm kho | [M24](03-screens-and-ui.md#m24-phiếu-nhập-hàng-kiểm-kho-tồn-ban-đầu) | phieu_kho, bien_dong_kho | TC [F46](02-requirements-and-calculations.md#510-danh-mục-con-công-nợ-kho) |
| [F47](02-requirements-and-calculations.md#510-danh-mục-con-công-nợ-kho) Giá vốn, lợi nhuận | [M15](03-screens-and-ui.md#m15-báo-cáo-theo-danh-mục-cấp-1), [M16](03-screens-and-ui.md#m16-báo-cáo-theo-hàng-hoá-cấp-2), [M17](03-screens-and-ui.md#m17-các-hoá-đơn-chứa-một-hàng-hoá-cấp-3) | dong_don_hang | [NT18](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT20](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F48](02-requirements-and-calculations.md#511-bán-khi-mất-mạng) Bán khi mất mạng | [M06](03-screens-and-ui.md#m06-thanh-toán), [M07](03-screens-and-ui.md#m07-thanh-toán-thành-công), [M25](03-screens-and-ui.md#m25-chờ-đồng-bộ-và-đơn-chờ-xử-lý) | don_hang, lưu trên máy | [NT21](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT23](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT24](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F49](02-requirements-and-calculations.md#511-bán-khi-mất-mạng) Đơn chờ xử lý | [M25](03-screens-and-ui.md#m25-chờ-đồng-bộ-và-đơn-chờ-xử-lý) | don_cho_xu_ly | [NT22](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT25](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F50](02-requirements-and-calculations.md#512-tải-và-nạp-bản-sao-lưu) Tải bản sao lưu | [M26](03-screens-and-ui.md#m26-sao-lưu-dữ-liệu) | bảng của phần được chọn (đọc), nhat_ky | [NT27](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT31](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F51](02-requirements-and-calculations.md#512-tải-và-nạp-bản-sao-lưu) Nạp bản sao lưu | [M26](03-screens-and-ui.md#m26-sao-lưu-dữ-liệu) | bảng của phần được chọn, nguoi_dung | [NT28](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT29](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT30](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu), [NT31](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F52](02-requirements-and-calculations.md#56-sổ-quỹ) Loại chi | [M14](03-screens-and-ui.md#m14-tạo-phiếu-thuchichuyển-quỹ), [M20](03-screens-and-ui.md#m20-cài-đặt) | loai_chi, giao_dich_quy | TC [F52](02-requirements-and-calculations.md#56-sổ-quỹ) |
| [F53](02-requirements-and-calculations.md#57-báo-cáo-thời-gian-xuất-file) Báo cáo khoản chi | [M27](03-screens-and-ui.md#m27-khoản-chi), [M19](03-screens-and-ui.md#m19-xuất-báo-cáo) | giao_dich_quy, loai_chi, dong_phieu_kho | [NT32](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |
| [F54](02-requirements-and-calculations.md#55-danh-sách-đơn-hàng) Xoá, Thùng rác, khôi phục | [M09](03-screens-and-ui.md#m09-chi-tiết-đơn-và-huỷ-đơn), [M28](03-screens-and-ui.md#m28-thùng-rác) | thung_rac, ban_ghi_da_xoa, don_hang, giao_dich_quy, phieu_thu_no, bien_dong_kho | [NT33](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) |

---

## 15. Các điểm còn cần xác nhận

### 15.2 Cần trước khi dùng thật

| # | Câu hỏi | Đang dùng tạm |
|---|---|---|
| X4 | Két và tài khoản rửa xe có tách khỏi cà phê không? Nếu chung, số dư app không khớp thực tế | Giả định tách riêng |
| X5 | Nước kính để ở danh mục Nước mát hay tạo danh mục riêng? | Hàng hoá trong Nước mát |
| X6 | Nước kính và nước mát bán theo lít, chai hay cả hai? | Nước kính theo lít |
| X7 | "Công việc phát sinh": mỗi lần nhập giá có đúng cách làm không? | Có, gợi ý 10.000đ |
| X8 | 13 giá rửa xe có đúng không? | Giá tham khảo |
| X9 | Giá nhớt, nước kính và hàng hoá của các danh mục còn lại | Chờ chủ tiệm nhập |
| X10 | Số dư ban đầu của tiền mặt và từng tài khoản, tính từ ngày nào | Chờ chủ tiệm nhập |
| X11 | Nghĩa vụ hoá đơn điện tử và thuế của tiệm | Chủ tiệm hỏi kế toán hoặc cơ quan thuế |

### 15.3 Đang làm theo đề xuất, có thể đổi

Cùng với Q1, Q2, Q5, Q6, Q11, Q12, Q14 và B1–B14 ở mục 1.6, đây là các đề xuất app đang làm theo. Chủ tiệm chưa xác nhận N30–N34.

| # | Đề xuất | Xem ở |
|---|---|---|
| N1 | Công tắc "Nhập giá khi bán" cho phụ thu | [F08](02-requirements-and-calculations.md#52-danh-mục-và-hàng-hoádịch-vụ), [M05](03-screens-and-ui.md#m05-sửa-dòng-hàng) |
| N2 | Hai loại mã: DH cho đơn, HD cho hoá đơn | [Mục 4.1](01-overview-and-business-flows.md#41-trạng-thái-đơn-hàng) |
| N3 | Trường ẩn "mảng kinh doanh" để mở rộng | [Mục 9.4](04-data-and-reports.md#94-chuẩn-bị-cho-mở-rộng-đx) |
| N4 | M08 có 3 tab Hoá đơn / Đang chờ / Đã huỷ; tab Đã huỷ lọc theo ngày huỷ | [M08](03-screens-and-ui.md#m08-danh-sách-đơn-hàng) |
| N5 | Phiếu thủ công bị huỷ được loại khỏi quỹ ở ngày của phiếu | [Quy tắc 18](02-requirements-and-calculations.md#61-quy-tắc) |
| N6 | Số dư ban đầu nằm trong đầu kỳ, không tính là thu | [Quy tắc 16](02-requirements-and-calculations.md#61-quy-tắc) |
| N7 | Các con số về tốc độ, khoá đăng nhập, thời gian khôi phục | [Mục 11](#11-yêu-cầu-phi-chức-năng-đx) |
| N8 | Hai mã chống trùng; máy thứ hai bị từ chối khi đơn đã thu tiền | [Mục 4.3](01-overview-and-business-flows.md#43-luồng-thanh-toán-kết-hợp) |
| N9 | Huỷ và tạo lại; doanh thu tính vào ngày thanh toán lại. | [Mục 4.4](01-overview-and-business-flows.md#44-luồng-huỷ-đơn) |
| N10 | Thu ngân chỉ thấy đơn huỷ thuộc hôm nay | [Mục 2.2](01-overview-and-business-flows.md#22-bảng-phân-quyền), [M08](03-screens-and-ui.md#m08-danh-sách-đơn-hàng) |
| N11 | Ở M06, khi có 1 khoản thì chọn hình thức khác là thay khoản đó | [M06](03-screens-and-ui.md#m06-thanh-toán) |
| N12 | Xoá dữ liệu thử một lần trước khi dùng thật | [Mục 4.7](01-overview-and-business-flows.md#47-luồng-bắt-đầu-sử-dụng) |
| N13 | Chuyển một phần F04, F23, F32, F34, F36 xuống P2 | [Mục 5](02-requirements-and-calculations.md#5-yêu-cầu-chức-năng) |
| N14 | Danh mục tối đa 2 cấp; hàng hoá đặt ở cha hoặc con đều được | [F39](02-requirements-and-calculations.md#510-danh-mục-con-công-nợ-kho) |
| N15 | Thu ngân chỉ ghi nợ cho khách chủ tiệm đã bật "Cho phép nợ"; thu ngân được thu nợ | [Mục 4.8](01-overview-and-business-flows.md#48-luồng-khách-nợ-yc-chi-tiết-đx) |
| N16 | Doanh thu tính đủ ngày bán; thu nợ chỉ tăng quỹ và trừ hoá đơn cũ nhất trước | [Mục 6.5](02-requirements-and-calculations.md#65-công-nợ) |
| N17 | Giá vốn tính theo bình quân các lần nhập | [Mục 6.6](02-requirements-and-calculations.md#66-kho-và-giá-vốn) |
| N18 | Hết hàng trên sổ vẫn cho bán, có cảnh báo | [Mục 6.6](02-requirements-and-calculations.md#66-kho-và-giá-vốn) |
| N19 | Chỉ tính lợi nhuận gộp, chưa trừ điện, nước, lương | [Mục 6.6](02-requirements-and-calculations.md#66-kho-và-giá-vốn) |
| N20 | Mất mạng vẫn bán và thu đủ tiền; không ghi nợ, thu nợ, huỷ hoá đơn | [Mục 4.10](01-overview-and-business-flows.md#410-luồng-bán-khi-mất-mạng-đx) |
| N21 | Đơn bán lúc mất mạng tính doanh thu theo giờ bán | [Mục 4.10](01-overview-and-business-flows.md#410-luồng-bán-khi-mất-mạng-đx) |
| N22 | Cho thu tiền đơn lưu tạm khi mất mạng; nếu hai máy cùng thu thì chủ tiệm xử lý | [Mục 4.10](01-overview-and-business-flows.md#410-luồng-bán-khi-mất-mạng-đx) |
| N23 | Chạy được ở máy tại tiệm bằng IP nội bộ, hoặc ở VPS bằng IP công cộng hay tên miền | [Mục 16.3](06-technology-and-deployment.md#163-giai-đoạn-a-máy-tính-cá-nhân), [Mục 16.4](06-technology-and-deployment.md#164-giai-đoạn-b-vps-hoặc-cloud) |
| N24 | Đơn vướng lệch tiền: thu dư thì phần dư ghi thu khác; thu thiếu thì ghi thêm giảm giá cả đơn | [Mục 4.10](01-overview-and-business-flows.md#410-luồng-bán-khi-mất-mạng-đx) |
| N25 | Thu ngân sửa được tên, số điện thoại, biển số khách, có nhật ký; không bật được "Cho phép nợ" | [Mục 2.2](01-overview-and-business-flows.md#22-bảng-phân-quyền), [M21](03-screens-and-ui.md#m21-khách-hàng-và-công-nợ) |
| N26 | Người bán bị khoá còn đơn chờ: chủ tiệm gửi hộ trên máy đó, đơn vào Chờ xử lý | [Mục 4.10](01-overview-and-business-flows.md#410-luồng-bán-khi-mất-mạng-đx) |
| N27 | Đơn có ghi nợ mất mạng khi gửi: chờ xác nhận, không báo thành công | [Mục 4.3](01-overview-and-business-flows.md#43-luồng-thanh-toán-kết-hợp) |
| N28 | Đăng xuất phải Lưu tạm hoặc Bỏ đơn đang nhập; phiên hết hạn thì giữ đơn trên máy | [Mục 3.3](01-overview-and-business-flows.md#33-quy-tắc-quay-lại) |
| N29 | Tồn ban đầu là số đếm thực tế, nhập được cả khi đã lỡ bán | [Mục 6.6](02-requirements-and-calculations.md#66-kho-và-giá-vốn) |
| N30 | Đơn ghi giấy tính doanh thu theo lúc nhập vào app, không ghi lùi ngày | [Mục 4.10](01-overview-and-business-flows.md#410-luồng-bán-khi-mất-mạng-đx) |
| N31 | Gửi lại phiếu cùng mã chống trùng nhưng khác nội dung: từ chối, cho xem phiếu đã ghi | [Mục 16.2](06-technology-and-deployment.md#162-điểm-dễ-sai-khi-lập-trình-đx), trường hợp 42 |
| N32 | Gửi lại Lưu tạm khác nội dung: xét như một lần sửa, theo phiên bản | [Mục 4.3](01-overview-and-business-flows.md#43-luồng-thanh-toán-kết-hợp) |
| N33 | Hai máy cùng huỷ một phiếu: chỉ huỷ một lần | [Mục 16.2](06-technology-and-deployment.md#162-điểm-dễ-sai-khi-lập-trình-đx), trường hợp 43 |
| N34 | Hai chủ tiệm khoá nhau cùng lúc: luôn còn ít nhất một chủ tiệm | [Mục 2.1](01-overview-and-business-flows.md#21-người-dùng), trường hợp 44 |
