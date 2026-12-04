# Rà soát thiết kế sau khi đổi sang AppManagers

04/12/2026 · Trạng thái: **đã sửa cả 16 điểm vào đề xuất** (04/12/2026); phần cần chạy thử thì làm ở các bước 1–7 và đầu giai đoạn 2, 3. Đối tượng: [đề xuất cấu trúc](2026-12-03-de-xuat-cau-truc-solution.md), đối chiếu với tài liệu 1.8 (mục 2.2, 4.3–4.10, 6, 9, 12, 13.1, 16). Phiên chính tự rà, không gọi agent. Chưa có code nên mọi điểm là suy luận từ thiết kế, chưa chạy thử.

**Kết luận:** khung 7 project và chiều phụ thuộc dùng được. Sửa điểm 1–3 trước khi chốt K4. Sửa điểm 4–6 trước khi tạo project.

## Mức cao: có thể sai tiền, kho hoặc mất sửa đổi

| # | Vấn đề | Cách sửa |
|---|---|---|
| 1 | Mục 2 "Chống trùng" ghi: tìm thấy kết quả cũ thì trả về. Với **Lưu tạm**, `ClientOrderId` giữ suốt đời đơn, nên lần sửa thứ hai sẽ bị coi là gửi lại và **mất thay đổi** | Lưu tạm có luật riêng theo 4.3: nội dung giống hệt thì coi là thành công; khác nội dung thì so phiên bản, đúng thì lưu, sai thì từ chối |
| 2 | Thứ tự khoá không có **phiếu kho, phiếu thu nợ, phiếu quỹ**. Hai lần huỷ cùng một phiếu nhập chạy song song có thể trừ kho hai lần | Thêm bậc "phiếu, theo id" sau đơn, trước khách. Khoá xong mới đọc trạng thái; phiếu đã huỷ thì không ghi nữa. Huỷ phiếu thu nợ: khoá các đơn được phân bổ → phiếu → khách, để không chạy đua với huỷ hoá đơn (6.5, quy tắc 4) |
| 3 | Cùng `IdempotencyKey` nhưng **khác nội dung** chưa có luật. Ví dụ: gửi phiếu chi 500.000đ bị treo, sửa thành 300.000đ rồi gửi lại. Máy chủ trả phiếu 500.000đ, người dùng tưởng đã ghi 300.000đ | So nội dung chính; khác thì trả `Conflict` và cho xem phiếu đã ghi. Tài liệu chưa nói nên cần người dùng đồng ý (Q1) |

## Mức trung bình

| # | Vấn đề | Cách sửa |
|---|---|---|
| 4 | Frontend: `auth` (phần chung) dùng `offline-sync` nằm trong `car-wash`. Trái quy tắc phần chung không tham chiếu module; phát sinh khi đổi tên hôm nay | `auth` khai kiểu `LogoutGuard`; `car-wash/offline-sync` hiện thực; `app/composition.ts` nối lại |
| 5 | Tham chiếu project trong .NET có tính bắc cầu: `CarWash.Api` vẫn gọi được `Domain`, `Host` gọi được mọi project. "Tham chiếu sai thì báo lỗi" ở bước 1 chưa đúng nếu chỉ dựa vào trình biên dịch. Sơ đồ cũng thiếu `CarWash.Api` → `Shared` | Bật `DisableTransitiveProjectReferences`, khai đủ tham chiếu trực tiếp. `Host` chỉ dùng `Infrastructure` ở `Program.cs` và `migrate` thì dùng test kiến trúc |
| 6 | Migration nằm ở `AppManagers.Infrastructure`, nhưng model chỉ đủ khi `Host` nạp CarWash. Chạy sai project khởi động có thể sinh migration xoá bảng | Một lệnh cố định với `--startup-project` là `Host`. Thử ở bước 3. Test so model với snapshot và đếm đủ 21 bảng |
| 7 | Khoá bằng `FOR UPDATE` chặn cả việc kiểm tra khoá ngoại. Lưu tạm ghi dòng hàng không theo thứ tự id có thể deadlock với Hoàn tất | Khách, sản phẩm, người dùng dùng `FOR NO KEY UPDATE`. Đơn giữ `FOR UPDATE` theo 16.2. Thêm test song song |
| 8 | Quy tắc "luôn còn ít nhất một chủ tiệm" (2.1): hai chủ tiệm khoá nhau cùng lúc thì có thể không còn ai. Khoá người dùng cũng chưa có bậc trong thứ tự | Khi khoá người dùng: khoá mọi dòng chủ tiệm đang hoạt động và người bị khoá, theo id, rồi mới đếm. Ghi vị trí bậc người dùng vào thứ tự khoá |
| 9 | `HasQueryFilter` chỉ ở 4 bảng. Truy vấn bắt đầu từ `FundEntry`, `Product`, `DebtReceipt` không được lọc, vì các bảng này không có cột mảng | Ghi rõ: các truy vấn đó phải nối với quỹ, thư mục, khách đã lọc. Bản đầu chỉ có một mảng nên chưa sai số liệu |
| 10 | Giai đoạn 1 có F36, nhưng không bước nào làm **màn xem nhật ký** (M20, P2). Mục 3 cũng chưa có API này | Thêm vào bước 7, API `/api/audit-logs`, chỉ chủ tiệm. Hoặc hoãn có ghi lại, vì là P2 (Q2) |

## Mức thấp

| # | Vấn đề | Cách sửa |
|---|---|---|
| 11 | `BusinessLine.CAR_WASH` khai ở `Shared`, nên phần chung biết tên module | Chuyển hằng số vào `CarWash.Domain`; `Shared` không cần `BusinessLine` ở bản đầu |
| 12 | `Counter`, `AuditLog` ở `Common` nên `CarWash.Domain` thấy được | Để ở thư mục riêng trong `Shared`; `Domain` không dùng |
| 13 | M20 gồm cả phần chung (tiệm, người dùng, nhật ký) và CarWash (hình thức, quỹ); chưa nói ai lắp màn | `app/` lắp các mục; mỗi feature góp phần của mình |
| 14 | Kiểm tra `Origin` sau Caddy cần đúng địa chỉ gốc | Cấu hình `ForwardedHeaders`, chỉ tin Caddy; thử ở bước 2 và 6 |
| 15 | Xoá sản phẩm trong lúc máy khác thêm vào đơn: khoá ngoại chặn nhưng ra lỗi 500 | Đổi lỗi khoá ngoại này thành `Conflict` |
| 16 | Mục 7 chưa nhắc WAL và nơi chạy công cụ sao lưu (16.5) | Chốt image PostgreSQL trước giai đoạn 5; ghi vào `deploy/` |

## Câu hỏi cho người dùng

- [x] Q1. Cùng mã chống trùng nhưng khác nội dung: từ chối và cho xem phiếu đã ghi? Người dùng chốt: **có**.
- [x] Q2. Màn xem nhật ký: làm ở bước 7 hay hoãn? Người dùng chốt: **làm ở bước 7**, vì đúng giai đoạn 1 ở mục 13.1.
- [x] Đồng ý sửa các điểm còn lại vào đề xuất.

Các câu T1–T13 ở đề xuất giữ nguyên. T3 cần trả lời trước bước 3.

**Máy lập trình lúc rà:** có .NET SDK 10.0.404; Docker Desktop chưa chạy, cần bật trước bước 2.
