# Rà soát giai đoạn 5 (07/12/2026)

Phạm vi: commit `f8a922a..afbe03e`: bộ thật `deploy/prod`, chặn `AllowedHosts`, script chứng chỉ, lệnh `reset-test-data`, sao lưu WAL-G lên R2.

Agent đã chạy: `code-reviewer`, `security-auditor`, `database-reviewer`, `business-rules-reviewer`. Không có màn hình mới nên không chạy `ui-reviewer`.

## Đã sửa

| # | Vấn đề | Mức | Cách sửa | Commit |
|---|---|---|---|---|
| 1 | Phiên kết thúc mà người bán không tự đăng xuất (người khác đăng nhập trên máy, bị khoá, đổi mật khẩu, bỏ 30 ngày) thì máy vẫn giữ đơn bán thử. Lệnh xoá vẫn chạy; đơn gửi lên sau đó thành hoá đơn thật | Cao | Người dùng chọn chặn ở máy chủ (T51): đơn ngoại tuyến có giờ bán trước lần `RESET_TEST_DATA` gần nhất vào Chờ xử lý. Test tái hiện trước khi sửa | 2d012ed, 36f9fdf |
| 2 | Lệnh xoá dữ liệu thử giống hệt ở bộ thử và bộ thật, câu xác nhận cố định | Trung bình | Người dùng chọn cho chạy lại nhưng xác nhận chặt hơn (T52): in tên tiệm, tên cơ sở dữ liệu, số dòng sẽ xoá, bắt gõ tên cơ sở dữ liệu | 45d6e05 |
| 3 | Khoá R2 trên máy chủ xoá được mọi bản sao lưu nếu máy bị mã độc | Trung bình | Người dùng chọn bật Bucket lock. Đặt 25 ngày, không phải 30, vì việc dọn bản thứ 31 xoá các đoạn WAL chỉ 29–30 ngày tuổi. Thêm token chỉ đọc cho khôi phục thử | af5ea29 |
| 4 | Script chứng chỉ ghi đè `server.key` trước khi ký và kiểm tra: gia hạn lỗi thì Caddy mất HTTPS | Vừa | Tạo trong thư mục tạm, kiểm tra xong mới chép. Thư mục gốc chỉ có một trong hai file thì dừng. Đã thử: IP công cộng bị từ chối, file cũ giữ nguyên | 3bf66c5 |
| 5 | `backup-list` lỗi bị nuốt, hiểu thành "chưa có bản nào", sao lưu đầy đủ lặp mỗi 5 phút | Vừa | Lỗi đọc danh sách báo `/fail`. Đã thử với S3Mock: kho trống trả `[]` mã 0, bucket thiếu trả mã 1 | c2a1a07 |
| 6 | Gửi WAL bị treo không bao giờ ghi lỗi, theo dõi vẫn báo ổn (mục 11.4 đòi báo khi trễ quá 15 phút) | Thấp | Còn file `.ready` cũ hơn 15 phút thì báo lỗi. Đã thử trong container | c2a1a07 |
| 7 | `restore-backup` báo nhầm "không có bản nào" khi đọc danh sách lỗi | Nhẹ | Đọc danh sách riêng, lỗi thì dừng | c2a1a07 |
| 8 | Đếm dòng trước khi khoá bảng, số ghi nhật ký có thể lệch | Nhẹ | `LOCK TABLE ... ACCESS EXCLUSIVE` trước khi đếm | 45d6e05 |
| 9 | Test xoá dữ liệu thử: tự nối DI, phụ thuộc thứ tự, lệch ngày lúc 0 giờ, chỉ kiểm tra mã HD | Nhẹ | Dùng `AddSharedUseCases`, đăng xuất trong `finally`, lấy ngày trước khi xoá, kiểm tra mọi dãy mã | 45d6e05 |
| 10 | Chuỗi kết nối chủ nằm trong `MigrateCommand` nhưng hai lệnh dùng | Nhẹ | Chuyển sang `Host/Database/OwnerConnectionString` | 45d6e05 |
| 11 | Bản `pg_dump` tay mặc định nằm trên ổ D: của máy chủ, không mã hoá | Thấp | Ghi thẳng ra USB | af5ea29 |
| 12 | Chú thích `.env.example` và phần đầu `compose.yml` thiếu cách dùng | Nhẹ | Sửa | af5ea29 |

## Không sửa

| Nhận xét | Lý do |
|---|---|
| Mở cổng 443 chỉ trên `LAN_IP` thay vì mọi card mạng | Nếu Wi-Fi chưa có IP lúc Docker khởi động thì Docker không mở được cổng, tiệm mất app sau khi máy khởi động lại. Tường lửa Windows đã chặn mạng ngoài (phần 1 hướng dẫn). Thử trên máy ở tiệm rồi mới quyết |
| Container `backup` dùng tài khoản chủ PostgreSQL | Đổi sang role riêng cần thử lại toàn bộ sao lưu với R2 thật. Để làm cùng lần thử R2 |
| `root.key` không có mật khẩu | Hướng dẫn đã dặn cất USB riêng, và `nameConstraints` giới hạn chỉ ký được cho IP nội bộ |
| Race giữa lúc kiểm tra phiên và lúc xoá | Hướng dẫn tắt app trước khi chạy lệnh. Có lọt thì đơn ghi sau khi xoá là đơn thật, còn đơn thử đã có T51 chặn |
| `CodeGenerator.ResetAsync` không kiểm tra transaction như `IssueAsync`, câu lỗi không nói thiếu mã nào | Chỉ một nơi gọi, luôn trong transaction. Lợi ích nhỏ |

## Câu hỏi cho người dùng

- Hàng được bật theo dõi kho lúc thử, nhập thử, rồi tắt theo dõi: giá vốn bình quân lúc thử vẫn còn sau khi xoá và bị coi là "giá vốn nhập tay". Xử lý: (a) giữ, ghi vào hướng dẫn để chủ tiệm xem lại giá vốn hàng không theo dõi kho sau khi xoá; hay (b) lệnh xoá cũng đưa giá vốn của các hàng này về 0?

## Chưa kiểm tra

- Chưa chạy lệnh `reset-test-data` thật sau khi sửa (cần người dùng đồng ý cho đúng lần đó); phần xoá đã có test với PostgreSQL thật.
- Bucket lock, token chỉ đọc chưa thử trên R2 thật.
