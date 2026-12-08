# Tiến độ dự án app quản lý rửa xe

Cập nhật lần cuối: 08/12/2026. Mục mới nhất ghi ở trên.

## Hiện trạng

| Mục | Trạng thái |
|---|---|
| Tài liệu thiết kế | Phiên bản 1.29, [mục lục](../tai-lieu-thiet-ke/00-MUC-LUC.md) |
| Giai đoạn | 5. Dùng thật trên máy cá nhân, đang làm phần A–C (theo [kế hoạch](../tai-lieu-thiet-ke/05-van-hanh-va-ke-hoach.md#131-bản-đầu)) |
| Thiết kế source base | Đã chốt 04/12/2026, [bản chốt](2026-12-04-thiet-ke-source-base.md) |
| Code | Giai đoạn 1 xong phần code (còn thử điện thoại thật, thử M10, M11, M20 bằng tay). Giai đoạn 2 ([kế hoạch](2026-12-06-ke-hoach-giai-doan-2.md)) xong phần code và đã rà ([rà soát](2026-12-06-ra-soat-giai-doan-2.md)); còn thử trên điện thoại thật. Giai đoạn 3 ([kế hoạch](2026-12-06-ke-hoach-giai-doan-3.md)) xong phần code và đã rà ([rà soát](2026-12-06-ra-soat-giai-doan-3.md)); còn thử trên điện thoại thật. Giai đoạn 4 ([kế hoạch](2026-12-07-ke-hoach-giai-doan-4.md)) xong phần code và đã rà ([rà soát](2026-12-07-ra-soat-giai-doan-4.md)); còn thử trên điện thoại thật và máy in. Giai đoạn 5 phần A–C xong code và đã rà ([rà soát](2026-12-07-ra-soat-giai-doan-5.md)); còn thử R2 thật và cài ở tiệm |
| Git, `CLAUDE.md` | Nhánh `main`; đã có commit đầu và tệp cấu hình repo (1a); ảnh và video tham chiếu không đưa vào Git; có `.gitignore`; `.claude/CLAUDE.md` đủ để bắt đầu; bổ sung cấu trúc và lệnh khi có code |
| Công cụ Claude | 24 skill, 8 subagent; đã chạy `system-architect` |

## Việc tiếp theo

- [x] Chủ tiệm trả lời Q1–Q3 ở [rà soát giao diện](2026-12-07-ra-soat-giao-dien.md#d-câu-hỏi-cho-chủ-tiệm), rồi sửa theo kế hoạch 6 đợt ([kết quả](2026-12-07-ra-soat-giao-dien.md#f-kết-quả-sửa-0708122026))
- [ ] Thử trên điện thoại thật các màn chưa xem trong rà soát giao diện (M05, M07, M17, M19, M22, bảng trượt, mất mạng)
- [ ] Nếu chủ tiệm muốn: máy chủ trả riêng mã hoá đơn trong danh sách giao dịch để M12 điện thoại không rớt 2 dòng (C10)
- [ ] Chủ tiệm trả lời N30: đơn ghi giấy nhập hôm sau thì doanh thu tính ngày nào
- [ ] Chủ tiệm xem 6 màn hình ở [Trang chủ tiệm duyệt](../tai-lieu-thiet-ke/00-CHU-TIEM-DUYET.md), phần C
- [ ] Thiết kế giao diện M03–M06 và thử với người bán hàng
- [x] Tạo `CLAUDE.md`, chạy `git init`
- [ ] Chạy `claude` trong terminal ở thư mục dự án và chọn tin cậy thư mục, rồi kiểm tra skill, subagent đã hiện
- [x] Dùng `system-architect` đề xuất cấu trúc solution cho giai đoạn 1
- [x] Sửa thiết kế theo [rà soát source base](2026-12-03-ra-soat-source-base.md), 20 điểm
- [x] Trả lời Q1, Q2 và sửa 16 điểm ở [rà soát AppManagers](2026-12-04-ra-soat-thiet-ke-app-managers.md)
- [x] Ghi quy tắc cần thiết vào tài liệu thiết kế: N31–N34, phiên bản 1.9
- [ ] Chủ tiệm xem N31–N34 (trang chủ tiệm duyệt, phần E)
- [x] Trước bước 3: trả lời T3 và T14 (cột lưu cách chia của phiếu thu nợ) ở [thiết kế source base](2026-12-04-thiet-ke-source-base.md#13-quyết-định-và-câu-hỏi-còn-mở)
- [x] Chốt K1b, K3–K7, K9, K12: [thiết kế source base](2026-12-04-thiet-ke-source-base.md). T1 làm song song; T2–T13 hỏi khi làm tới
- [x] Lên kế hoạch bắt đầu: bước 0 (commit đầu) và chia bước 1 thành 1a–1f
- [x] Bước 1, việc 1a: tệp cấu hình repo
- [x] Bước 1, việc 1b: solution `AppManagers`, 7 project, `UnitTests`, tham chiếu đúng sơ đồ
- [x] Bước 1, việc 1c: analyzer cấm `double`, `float`, `Math.Round`, `decimal.Round`
- [x] Bước 1, việc 1d: test kiến trúc `Host` chỉ dùng `Infrastructure` ở `Program.cs`, `CarWash.Domain` chỉ dùng `Shared.Common`
- [x] Bước 1, việc 1e: `/api/health`, ProblemDetails có `code`; thử trạng thái dạng chuỗi và `AddValidation()`
- [x] Bước 1, việc 1f: React trống với Vite, proxy `/api`, ESLint, Prettier, Vitest
- [x] Đổi nhánh `master` thành `main`
- [x] Bật Docker Desktop trước bước 2 của giai đoạn 1
- [x] Tạo project xong thì ghi cấu trúc thư mục và lệnh vào `.claude/CLAUDE.md`
- [ ] Trước khi dùng thật: trả lời X4–X11
- [x] Bước 3: role PostgreSQL riêng cho app, không dùng siêu quản trị
- [ ] Trả lời 7 câu hỏi về ràng buộc dữ liệu (mục 05/12 bên dưới), rồi thêm ràng buộc còn thiếu bằng migration mới
- [x] Bước 5: CSP, `Permissions-Policy`, `Cross-Origin-Opener-Policy`: `SecurityHeadersTests` qua, đã commit
- [x] Bước 6: cookie `Secure` luôn bật, `Clear-Site-Data: "cache"` khi đăng xuất. Khoá Data Protection không cần: phiên là mã ngẫu nhiên tra trong bảng, không ký bằng Data Protection
- [x] Bước 6: bỏ `roleUntilLoginExists` ở `frontend/src/app/App.tsx`, lấy vai trò từ phiên; tạo lại router khi đổi người (đăng xuất thì nạp lại trang)
- [x] Bước 6: 401, 403 trả ProblemDetails có `code`, không chuyển hướng (máy chủ xong); React đưa 401 về đăng nhập, 403 hiện không có quyền (6f)
- [x] Bước 6: Đăng xuất là nút gọi POST, không phải trang `/logout`
- [x] Giai đoạn 2: đăng xuất hỏi Lưu tạm / Bỏ đơn / Ở lại theo N28, xoá đơn đang nhập trên máy
- [x] Giai đoạn 4: chặn đăng xuất khi còn đơn chờ đồng bộ (N28). Phiên hết giữa chừng thì giữ đơn đang nhập và đơn chờ (mục 3.3, 16.2), không xoá
- [x] Trả lời 4 câu hỏi ở [rà soát giai đoạn 2](2026-12-06-ra-soat-giai-doan-2.md#câu-hỏi-cho-người-dùng); cách làm ghi ở [kế hoạch giai đoạn 3](2026-12-06-ke-hoach-giai-doan-3.md#1-quyết-định-của-người-dùng-06122026)
- [ ] Mục 11.5: lưu tạm và thanh toán chưa ghi nhật ký (thiếu từ giai đoạn 2), chờ người dùng quyết làm lúc nào
- [x] Giai đoạn 3: bước 12 (rà giai đoạn bằng 5 agent, sửa 14 việc)
- [x] Trả lời 4 câu hỏi ở [rà soát giai đoạn 3](2026-12-06-ra-soat-giai-doan-3.md#câu-hỏi-cho-người-dùng); kho khi bật lại theo dõi đã sửa (tài liệu 1.24)
- [x] Giai đoạn 4: M08 phần nợ (dòng "Còn nợ" chữ đỏ, bộ lọc "Còn nợ", tổng "Trong đó còn nợ")
- [ ] Giai đoạn 3: chạy migration `TightenDebtReceiptChangeAndStockMovementIndex` trên bộ thử; thử M12–M14, M21–M24, M06 ghi nợ trên điện thoại thật ở 360 px, chữ 130%
- [ ] Giai đoạn 2: thử M03–M09, M20, M21 trên bộ thử bằng phiên thật ở 360 px và 1.200 px, chữ 130%; chạy migration `AddCashMethodFundCheckAndDraftsIndex` trên bộ thử (kiểm tra trước không có hình thức tiền mặt thiếu quỹ)
- [ ] Bảng trượt: lỗi nhập đưa focus về ô lỗi đầu tiên (`useFieldErrors`); M04 dùng chung bảng huỷ đơn lưu tạm với M09
- [x] Bước 7: M01 hiện tên tiệm (API `/api/settings/shop-name` mở, chỉ trả tên tiệm)
- [ ] Bước 7: thử M20 bằng tay trên bộ thử với phiên đăng nhập thật (thêm, sửa, khoá, đặt lại mật khẩu, nhật ký) ở 360 px và 1.200 px, chữ 130%
- [ ] Bước 8: thử M10 bằng tay trên bộ thử với phiên đăng nhập thật (thêm, đổi tên, chuyển, ẩn, lên/xuống, xoá) ở 360 px và 1.200 px, chữ 130%
- [x] Bước 9: thêm, chuyển sản phẩm phải lấy khoá cây thư mục `car-wash.categories` như M10, để không chạy đua với xoá thư mục
- [ ] Bước 9: thử M11 bằng tay trên bộ thử với phiên đăng nhập thật (thêm, sửa, ngừng bán, xoá; tạo 8 thư mục và sản phẩm mẫu theo "Xong khi" giai đoạn 1)
- [ ] Bước 10: máy tính ghép M10 (trái) + M11 (phải), form sản phẩm là khung phải (người dùng chốt để sau khi thử điện thoại thật)
- [x] Giai đoạn 2: thêm dòng đơn đọc sản phẩm có khoá (`FOR NO KEY UPDATE`); test chạy song song với xoá sản phẩm qua
- [x] Trước khi bán thật: bộ thật `deploy/prod` với `AllowedHosts` đúng địa chỉ (app không khởi động nếu là `*`), tách mạng, `no-new-privileges`, `cap_drop`, chứng chỉ gốc có `nameConstraints`; tường lửa chỉ mạng riêng (hướng dẫn). Không đặt HSTS: trình duyệt bỏ qua khi vào bằng IP
- [x] Giai đoạn 5, phần B: lệnh admin `reset-test-data` xoá dữ liệu thử theo mục 4.7 bước 5
- [x] Giai đoạn 5, phần C: sao lưu liên tục bằng WAL-G lên Cloudflare R2, báo lỗi qua healthchecks.io
- [ ] Giai đoạn 5: tạo bucket R2 (có Bucket lock 25 ngày), khoá API, token chỉ đọc, khoá mã hoá, hai check healthchecks.io; thử sao lưu với R2 thật; khôi phục thử lên một máy khác (hướng dẫn bán thật, phần 2 và 7)
- [x] Giai đoạn 5: rà bằng 4 agent, sửa 12 việc ([rà soát](2026-12-07-ra-soat-giai-doan-5.md))
- [ ] Trả lời câu hỏi ở [rà soát giai đoạn 5](2026-12-07-ra-soat-giai-doan-5.md#câu-hỏi-cho-người-dùng): giá vốn còn lại của hàng đã thôi theo dõi kho khi xoá dữ liệu thử
- [ ] Giai đoạn 5: cài bộ thật trên máy ở tiệm theo [hướng dẫn bán thật](huong-dan-ban-that.md), làm đủ danh sách cuối mục 16.3
- [ ] Thử bộ thử trên điện thoại thật qua `https://LAN_IP:8443` (bước 10)
- [x] Bước 10: rà giai đoạn 1 bằng 5 agent, sửa lỗi thật ([rà soát](2026-12-06-ra-soat-giai-doan-1.md))
- [x] Trả lời 5 câu hỏi ở [rà soát giai đoạn 1](2026-12-06-ra-soat-giai-doan-1.md#câu-hỏi-cho-người-dùng): giới hạn đăng nhập T21, nhật ký đăng nhập, giá vốn số lẻ, thu thiếu khi giảm %, giảm 0
- [x] Giai đoạn 4: thu thiếu ở đơn giảm cả đơn theo % đổi sang giảm VNĐ (T39)
- [x] Chốt lệch thiết kế repository: phần chung sửa thiết kế cho khớp code; CarWash tách `ICarWashRowLocks`, `I...Queries` (R1, 06/12/2026)
- [ ] Mất mạng ở M10, M11, M20: làm mờ nút ghi, ghi "Cập nhật lúc" trên dữ liệu cũ (7.0)
- [ ] Việc "Để sau" khác ở [rà soát giai đoạn 1](2026-12-06-ra-soat-giai-doan-1.md#để-sau)

## Đã thực hiện

### 08/12/2026

- M01 máy tính: khung đăng nhập thành thẻ trắng nổi, bo góc, có bóng, giữa nền xanh nhạt; vẫn rộng khoảng 400 px. Điện thoại không đổi
- Biểu tượng app (tab trình duyệt, cài lên điện thoại, M01) đổi từ giọt nước sang bảng kẹp giấy có ba dấu tích, cho đúng ý quản lý
- Demo trên Render: `render.yaml` một dịch vụ Docker (backend phục vụ React), cơ sở dữ liệu Neon; app nhận `ReverseProxy:TrustedNetworks` (dải địa chỉ, ví dụ 10.0.0.0/8) vì proxy của Render không có IP cố định. Các bước: [huong-dan-demo-render.md](huong-dan-demo-render.md)
- Chủ tiệm trả lời Q1–Q3 (tài liệu 1.29): nút Tạo đơn màu cam ở mọi nơi, máy tính bỏ nút lớn ở M02; đổi "sản phẩm" thành "hàng hoá" trong tài liệu và giao diện; menu dưới có biểu tượng, nhãn "Tài khoản"
- M13 Chi tiết quỹ: bỏ chữ tiêu đề và nút quay lại "Sổ quỹ" (tiêu đề vẫn còn cho trình đọc màn hình); nút "Thêm, sửa tài khoản" lên thanh trên cùng cạnh Kỳ và Xuất, máy tính dồn phải, điện thoại hẹp xuống dòng
- Máy tính: mọi trang (form, chi tiết, cài đặt như Hình thức thanh toán, Thông tin tiệm, Tài khoản và quỹ, chi tiết khách) rộng bằng menu ngang, không còn chừa nửa phải trống; số tiền ở bảng nhãn đứng sát nhãn. M08: nút Chờ đồng bộ ở bên phải ô tìm, như nút Thêm ở M11
- Sửa giao diện đợt 1–3: nhật ký M20 có chữ cho mọi việc và trường (C15); M18 không lặp tên lựa chọn; thanh đơn M03 ẩn khi trống; nút Chờ đồng bộ ghi "Đã đồng bộ hết ✓" khi không còn đơn; số lượng M23 tô màu như tiền; dải M09 ghi "từ đơn DH..."; hàng 2–4 nút luôn một hàng chia đều (A1); mọi ô chọn cùng mũi tên (A5); Xuất cạnh thẻ tổng (A3); M23 một nút bật tắt "Chỉ hàng hết hoặc âm" (A4); dòng báo cáo, thư mục bấm được cả dòng, không gạch chân (A6); trang Thêm có biểu tượng, ›, Đăng xuất đỏ tách riêng (C18); sửa hai chỗ CSS bị luật gốc đè (M02, dải ngoại tuyến)
- Sửa giao diện xong đợt 4–6 của [rà soát giao diện](2026-12-07-ra-soat-giao-dien.md#f-kết-quả-sửa-0708122026), mỗi việc một commit, đã xem lại bằng ảnh chụp trên bộ thử:
  - Máy tính: M08 lọc bên trái, bảng có cột; M12 mỗi phần một cột; M11, M21, M23 có tiêu đề cột; dòng báo cáo thấp đều
  - M01 căn giữa, có biểu tượng app, nút mắt thay chữ "Hiện" (Edge tự thêm nút mắt riêng, nay ẩn); `StrokeIcon` chuyển sang `shared/icons`
  - M03 giá gốc gạch ngang, hàng chip mờ dần ở mép khi còn cuộn được; M04 một tiêu đề, hai nút Sửa cùng kiểu; M06 trống có tiêu đề và quay lại; M13 nhóm một quỹ không lặp 4 số; M15, M16 bỏ tiêu đề lặp; M20 máy tính ẩn "‹ Cài đặt"; M21 Ngừng dùng là nút nguy hiểm có hỏi lại; M23 tên trước mã; M25 có "‹ Đơn hàng" và dấu ✓ khi trống
  - Không sửa A8, C10, C12; lý do ghi ở bản rà soát
- 500 test React qua; lint, kiểu qua. Không đụng backend
- Menu ngang máy tính của chủ tiệm có thêm Danh mục, trước Hàng hoá; đường dẫn M17 vẽ cấp trên thành nút viền bo tròn, cấp đang xem chữ đậm (tài liệu 1.32, người dùng chọn)
- M15 thử kiểu thẻ tổng + danh sách xếp hạng, người dùng xem rồi chọn quay lại bảng: giữ bảng theo tài liệu, thêm thanh tỉ lệ doanh thu (vẽ SVG vì CSP chặn style nội tuyến) và % dưới số tiền, dòng con có vạch trái, tên thư mục thẳng hàng, mũi tên mở xoay
- M15 dạng cây theo ảnh mẫu người dùng gửi: mũi tên nhỏ bên trái (vùng bấm 48 px), cha chữ đậm, con thụt vào chữ thường, tên chữ màu thường, thanh tỉ lệ ngay sau doanh thu (dòng tổng thanh 100%), nút Mở tất cả / Thu gọn tất cả. Dòng tổng báo cáo đổi nền vàng sang xanh nhạt `#EAF2FC`. **Khác tài liệu** mục 8.4 (nền `#FFF8E1`) và M15 (chưa có nút Mở tất cả, thanh tỉ lệ): chưa sửa tài liệu, chờ người dùng đồng ý
- M15 bỏ dấu `›` sau tên thư mục (người dùng tưởng là còn thư mục con), thay bằng gạch chân để biết bấm được; rê chuột thì tên đổi màu chính
- M15 tên thư mục màu xanh liên kết như số hoá đơn (vẫn gạch chân). M16 bỏ đường dẫn "Báo cáo › Tất cả hàng hoá", chia trang 50 hàng mỗi trang ở máy (máy chủ trả cả danh sách), bỏ dấu `›` sau tên hàng; M17 bỏ dấu `›` sau số hoá đơn. **Khác tài liệu** M16 (nút Đường dẫn về cấp 1; tab Theo thư mục thay thế): chờ người dùng đồng ý sửa tài liệu
- M15 nút Mở tất cả / Thu gọn tất cả đổi thành nút biểu tượng mũi tên đôi trong ô tiêu đề cột Thư mục, cùng cột với mũi tên từng dòng (xoay xuống khi đã mở hết; tên nút đọc cho trình đọc màn hình và hiện khi rê chuột)
- Đổi tên gọi "thư mục" thành "danh mục" trên toàn app (màn hình, thông báo lỗi máy chủ, nhật ký, file xuất `DoanhThuDanhMuc_...`), test, chú thích và tài liệu thiết kế (v1.31, người dùng chọn đổi toàn bộ). Giữ "thư mục" ở chỗ nghĩa là thư mục chứa file. Menu cài đặt M20 ghi "Menu cài đặt bên trái" để không lẫn với danh mục hàng hoá
- M15 bỏ gạch chân tên danh mục, chỉ giữ màu xanh liên kết (người dùng chọn)
- M15 bỏ thanh tỉ lệ % doanh thu (người dùng chọn); cột doanh thu dùng lại `FigureCells` như M16. Phần "Khác tài liệu" về thanh tỉ lệ ở trên không còn
- M17 đường dẫn giống tiêu đề chi tiết khách hàng: cấp trên chữ xanh không viền, dấu ›, cỡ chữ tiêu đề (người dùng chọn). **Khác tài liệu** M17 (1.32: cấp trên là nút viền bo tròn): chờ người dùng đồng ý sửa tài liệu
- M10 giống các trang danh sách khác: máy tính ẩn chữ tiêu đề, nút **Thêm danh mục** góc phải trên cùng, danh sách rộng hết trang, mỗi danh mục một hàng có tiêu đề cột (Danh mục, Hàng hoá đang bán, Trạng thái); con thụt tên vào, chữ thường. Điện thoại giữ thẻ như cũ. Chưa xem bằng trình duyệt
- M10 chia trang như M11: máy tính vừa một màn (dòng cao bằng nhau, tên dài cắt bằng "…"), điện thoại 50 dòng; trang giữ trên đường dẫn. Con đứng đầu trang ghi "Cha › Con". Chưa xem bằng trình duyệt
- M10 con nối với cha bằng đường kẻ kiểu cây (└), cả thẻ con thụt vào trên điện thoại và máy tính; máy tính cột số và trạng thái rộng cố định để vẫn thẳng hàng. Chưa xem bằng trình duyệt
- M11 trang chi tiết hàng hoá chia ba thẻ Thông tin, Giá, Tồn kho như thẻ khách hàng M22; nhãn trái, giá trị phải; nút bật, tắt theo dõi tồn kho nằm trong thẻ Tồn kho. Chưa xem bằng trình duyệt
- Tiêu đề dạng đường dẫn "Trang cha › Trang này" như M22 (component chung `BreadcrumbHeading`) thay cho nút ‹ quay lại và tiêu đề riêng ở các trang chi tiết, thêm, sửa: hàng hoá, danh mục, phiếu quỹ, phiếu kho, lịch sử nhập xuất, đơn hàng, thanh toán, thu nợ, chờ đồng bộ, người dùng. Trang chi tiết bỏ phần lặp "Hàng hoá:", "Danh mục:", "Người dùng:" trước tên. Giữ nút ‹ ở Cài đặt, Danh mục mở từ đơn, Giỏ hàng (trang không có tiêu đề hiện). Chưa xem bằng trình duyệt
- File xuất M15 không lặp số: thư mục có con chỉ xuất các con và dòng "Trực tiếp", không xuất dòng cha (tài liệu 1.30, mục 10.5)
- M10 có ô tìm như M11: tìm theo tên, gõ không dấu được; con khớp thì hiện kèm cha, cha khớp thì hiện cả con; gõ tìm thì về trang 1. **Khác tài liệu** M10 (bố cục chưa có ô tìm): chờ người dùng đồng ý sửa tài liệu. Chưa xem bằng trình duyệt
- M09 chi tiết đơn: phần Khách và Lịch sử đổi từ dòng chữ nối, gạch đầu dòng sang các dòng nhãn trái, giá trị phải như chi tiết hàng hoá (M11), khách (M21). Chưa xem bằng trình duyệt
- Bỏ hẳn nút ‹ quay lại (`BackLink`), mọi trang dùng tiêu đề "Trang cha › Trang này": giỏ hàng M04 "Thêm hàng › Giỏ hàng", các mục Cài đặt "Cài đặt › Người dùng" (máy tính ẩn "Cài đặt ›" vì menu cài đặt đã ở bên trái), danh mục mở từ đơn "Đơn đang nhập › Danh mục". Màn rộng (từ 48rem) mở trang giỏ hàng thì về M03, nơi giỏ hàng là cột phải (M04, mục Máy tính). Chưa xem bằng trình duyệt
- M06 Thanh toán trên máy tính (từ 1200 px): hai cột như tài liệu, tóm tắt đơn chỉ xem (mã đơn, khách, dòng hàng, tổng, giảm cả đơn) bên trái, số phải trả và các khoản bên phải; điện thoại giữ một cột. Chưa xem bằng trình duyệt
- Máy tính: chi tiết danh mục và form thêm, sửa hàng hoá cũng rộng bằng menu ngang như các trang khác. Chưa xem bằng trình duyệt
- M03 trên máy tính: giỏ hàng bên phải cao vừa màn; tổng, Khách phải trả, Lưu tạm, Thanh toán luôn thấy; chỉ các dòng hàng cuộn, ẩn thanh cuộn theo yêu cầu chủ tiệm. Chưa xem bằng trình duyệt
- M09 chi tiết đơn: nút (Thu nợ, Mở đơn, Huỷ và tạo lại, Huỷ đơn) luôn thấy cuối màn. Máy tính: cột phải cao vừa màn như giỏ M03, tổng tiền và nút cố định, khoản thanh toán, phiếu quỹ, lịch sử cuộn. Điện thoại: khối nút dính dưới, trên menu dưới. Chưa xem bằng trình duyệt

### 07/12/2026

- Rà giao diện toàn app bằng ảnh chụp thật (360 px, 360 px chữ 130%, 1.280 px; chủ tiệm và thu ngân, khoảng 110 ảnh) và lên kế hoạch sửa 6 đợt: [rà soát giao diện](2026-12-07-ra-soat-giao-dien.md). Lỗi thật: nhật ký M20 hiện mã và JSON thô cho việc từ giai đoạn 2. Chưa sửa code
- Thêm `scripts/seed-demo-data.mjs`: tạo dữ liệu mẫu trên bộ thử để xem mọi màn có số liệu, chỉ gọi API như app thật nên máy chủ tự tính tiền, kho, nợ, quỹ. Gồm thư mục cấp 2, 9 sản phẩm (có giảm sẵn, ngừng bán, theo dõi kho), tồn ban đầu, phiếu nhập, kiểm kho, 3 khách (2 được nợ), thu ngân `thungan.mau`, 36 hoá đơn 6 ngày qua (gửi như đơn ngoại tuyến vì đơn trực tuyến luôn lấy giờ máy chủ), 1 đơn chờ xử lý, hoá đơn hôm nay (thối tiền, giảm giá, chia khoản, ghi nợ, một hoá đơn huỷ), đơn lưu tạm, thu nợ, phiếu quỹ (một phiếu huỷ). Đã chạy thử trọn vẹn trên cơ sở dữ liệu tạm rồi xoá; chưa chạy trên `app_managers_dev` vì cần mật khẩu chủ tiệm
- Làm lại danh mục Cài đặt (M20): mỗi mục có biểu tượng, tên chữ đậm và một dòng gợi ý nội dung; mục đang mở có vạch và biểu tượng màu chính; điện thoại có mũi tên ›; máy tính danh mục rộng hơn, đứng yên khi cuộn, trang /settings có khung trống nhắc chọn mục. Thứ tự và tên 5 mục giữ nguyên. Chưa xem lại trên trình duyệt
- Menu ngang của chủ tiệm bỏ mục Cài đặt, chuyển vào nút tài khoản góc phải (tài liệu 1.28, mục 3.2). Làm lại khung nút tài khoản: đầu khung có hình tròn lớn, họ tên, nhãn vai trò; các mục rõ hơn; Đăng xuất màu đỏ, tách riêng ở dưới. Trang Cài đặt hiện tiêu đề cả trên máy tính. Điện thoại không đổi. Chưa xem lại trên trình duyệt
- Sổ quỹ (M12) trên máy tính: nút Tạo phiếu đứng ngay sau Xuất thay vì ở mép phải. Chưa xem lại trên trình duyệt
- Rà giao diện máy tính bằng ảnh chụp thật 40 trang ở 1280 và 1200 px (bộ thử, Playwright ở thư mục tạm; không trang nào cuộn ngang). Đã sửa: lịch sử nhập xuất (M23) bị cắt chữ vì khổ 40rem, nay rộng 75rem; cột nợ ở M21 bị cắt ngày, nay rộng hơn; nút Xuất (M21, M23) và Chờ đồng bộ (M08) không kéo hết hàng; nút Thêm thư mục (M10) rộng bằng danh sách; chi tiết khách, phiếu quỹ, phiếu kho, thu nợ có nhãn một cột và giá trị ngay bên cạnh (lớp chung `fact-rows`); M17 ẩn tiêu đề trên máy tính như M15, M16 (đường dẫn đã có tên hàng); M12 nhãn và số của 4 số dư cùng căn phải. Chưa sửa, chờ chủ tiệm: M10 bảng hai khung, M02 khung "đơn chờ xử lý" và hai nút Tạo đơn hàng, trang chi tiết sản phẩm, thư mục, người dùng còn các nút xếp dọc kiểu điện thoại, danh sách M08, M11, M21, M23 chưa có tiêu đề cột
- Sửa giao diện Chi tiết quỹ (M13) trên máy tính theo mục "Máy tính" của M13: bảng các quỹ, hàng tiêu đề cột Đầu kỳ, Tổng thu, Tổng chi, Cuối kỳ; dòng tổng nhóm (Tổng quỹ, Tiền mặt, Ngân hàng) nền xanh nhạt, mỗi quỹ một hàng có nút bên phải; nút Thêm, sửa tài khoản không trải hết hàng. Điện thoại giữ như cũ. Chưa xem lại trên trình duyệt
- Sửa giao diện Sổ quỹ (M12) trên máy tính theo mục "Máy tính" của M12: kỳ, Xuất và Tạo phiếu cùng hàng đầu; 4 số dư nằm ngang; Xem chi tiết nằm trong khung số dư (cả điện thoại, như wireframe); bộ lọc gọn bên trái; bảng giao dịch có tiêu đề cột. Chưa xem lại trên trình duyệt
- Sửa giao diện báo cáo: đường dẫn "Báo cáo › ..." thẳng hàng (M16, M17); ô chọn thư mục ở M16 gọn lại, có mũi tên ▾, trên máy tính rộng 18rem. Chưa xem lại trên trình duyệt
- Chi tiết khách (M21): bỏ dòng chữ "‹ Khách hàng". Tiêu đề thành đường dẫn "Khách hàng › Chị Lan" cùng cỡ chữ (người dùng chọn trong 4 kiểu); "Khách hàng" là liên kết chữ xanh, vùng bấm 48 px. Thông tin và các nút gom trong một thẻ trắng, nút cách bằng đường kẻ; máy tính xếp 3 thông tin ngang. Đã xem ảnh chụp ở 1440 và 360 px (bộ thử, thu ngân). Các trang khác giữ link quay lại cũ

**Rà giao diện toàn bộ 43 trang** (4 agent `ui-reviewer` theo nhóm màn; người dùng chọn sửa nặng và trung bình theo 4 commit)

- [x] Mất mạng giữa chừng: TanStack mặc định tạm dừng lệnh nên màn treo ở đang tải, lệnh ghi tự gửi khi có mạng lại; đặt `networkMode: 'always'`
- [x] Nút cần máy chủ mờ khi mất mạng (M09 huỷ, M10, M11, xoá, M19, tài khoản, hình thức thanh toán, khách); M04, M06 cảnh báo "Chỉ một máy thu tiền đơn này" khi mở đơn lưu tạm lúc mất mạng
- [x] Form quỹ, kho, khách, số dư ban đầu: bấm Lưu khi còn ô sai thì focus ô sai đầu tiên (`showFieldErrorsInForm`)
- [x] Lỗi trung bình: dòng khách cao gấp đôi và nhãn sản phẩm đè nhau trên máy tính; M02 hai nút Tạo đơn hàng; dữ liệu cũ ghi "Cập nhật lúc"; M09 cảnh báo quỹ âm sau khi hoàn (việc để sau từ giai đoạn 2); M25 Bỏ khỏi máy hỏi lại; khung hỏi nhận focus (`ConfirmPanel`), M07 dùng `PageHeading`, lý do huỷ trống thì focus ô; nút trên dòng đổi "Đang lưu..." và lỗi hiện ở dòng đó; M10 có nút quay lại đơn khi mở từ M03. 492 test React qua; lint, kiểu, build qua
- [ ] Còn lại (thấp, chưa sửa): cỡ chữ số tiền chính 32 px (8.2), khoảng cách 8 px nút chuyển trang và nút ▸ báo cáo, tiêu đề bảng báo cáo không dính, chênh lệch ở chi tiết kiểm kho, M02 đơn chờ mở M09 và "1 giờ" thiếu phút, `Sheet.css` dùng `75rem`, `.settings-back` không có tác dụng, trang in thiếu đường về, bố cục máy tính lệch tài liệu (M12, M15–M17, M10)
- [ ] Hỏi người dùng: thứ tự ô M22 khác tài liệu; khoảng cách 8 px giữa dòng menu
- [ ] Chưa mở app: thử 360 px chữ 130%, điện thoại thật, chế độ máy bay

**Giai đoạn 5: rà soát** ([chi tiết](2026-12-07-ra-soat-giai-doan-5.md))

- [x] Chạy `code-reviewer`, `security-auditor`, `database-reviewer`, `business-rules-reviewer` trên `f8a922a..afbe03e`
- [x] Người dùng chốt (tài liệu 1.27): đơn ngoại tuyến bán trước lần xoá dữ liệu thử vào Chờ xử lý (T51); lệnh xoá chạy lại được nhưng in tên tiệm, tên cơ sở dữ liệu, số dòng và bắt gõ tên cơ sở dữ liệu (T52); bật Bucket lock R2 (đặt 25 ngày để việc dọn bản cũ vẫn chạy)
- [x] Sửa script chứng chỉ (lỗi giữa chừng không hỏng cặp khoá đang chạy), `backup-loop` (báo WAL treo quá 15 phút, không nuốt lỗi danh sách), `restore-backup`, test xoá dữ liệu thử, hướng dẫn (token chỉ đọc, `pg_dump` ra USB)
- [x] 775 test backend qua; script chứng chỉ thử 4 trường hợp; WAL-G thử với S3Mock (kho trống `[]` mã 0, bucket thiếu mã 1); điều kiện WAL treo thử trong container
- Chưa chạy lệnh `reset-test-data` thật sau khi sửa (cần người dùng đồng ý cho đúng lần đó)

**Giai đoạn 5: sao lưu liên tục (phần C)**

- [x] Người dùng chọn WAL-G + Cloudflare R2; báo lỗi qua healthchecks.io
- [x] Image `app-managers-db` (`deploy/postgres/Dockerfile`): postgres:17-trixie + WAL-G 3.0.10 (Apache 2.0, phát hành 17/11/2026), tải kèm mã sha256 ghim
- [x] Bộ thật: PostgreSQL gửi WAL lên R2 (`archive_timeout` 120 giây), mã hoá libsodium trước khi gửi. Container `backup`: 5 phút một lần xem `pg_stat_archiver` rồi báo healthchecks (lỗi thì `/fail`, mất tin 15 phút thì healthchecks tự báo); từ 2 giờ sáng giờ Việt Nam làm bản đầy đủ nếu hôm nay chưa có, giữ 30 bản. Chỉ db và backup ra Internet (mạng `egress`)
- [x] `restore-backup`: khôi phục bản mới nhất hoặc về một thời điểm; từ chối thư mục dữ liệu không trống, kể cả khi không đọc được bên trong (lỗi tìm ra lúc thử)
- [x] Đã thử với S3Mock thay R2: bản đầy đủ, gửi WAL, khôi phục mới nhất và về thời điểm (đúng số dòng), báo lỗi khi kho hỏng và tự hết khi kho tốt lại, không tải được khi thiếu khoá. Chưa thử R2 thật, healthchecks.io thật
- [x] Hướng dẫn bán thật: chuẩn bị R2, khoá, healthchecks (phần 2), khôi phục thử lên máy khác (phần 7), khi máy chủ hỏng (phần 8)
- Còn volume trống `app-managers-walgtest-db` của lần thử (kiểu tmpfs, không có dữ liệu); xoá khi người dùng đồng ý

**Giai đoạn 5: xoá dữ liệu thử (phần B)**

- [x] Người dùng chốt: còn người đăng nhập thì lệnh từ chối; ngày bắt đầu của quỹ đặt về ngày xoá; hàng không theo dõi kho giữ giá vốn nhập tay
- [x] Lệnh `reset-test-data` chạy bằng tài khoản chủ DB (app không có quyền TRUNCATE và xoá biến động kho), hỏi câu xác nhận gõ tay. Một transaction: xoá 10 bảng phát sinh bằng một câu TRUNCATE không CASCADE, số dư quỹ về 0, tồn và giá vốn hàng theo dõi kho về 0, 9 dãy mã về đầu (giữ SP, TB), ghi nhật ký `RESET_TEST_DATA` nguồn ADMIN
- [x] Phần chung chỉ gọi `ITestDataEraser` của module, không biết bảng của rửa xe
- [x] 2 test với PostgreSQL thật (từ chối khi còn phiên; xoá đúng, giữ đúng, hoá đơn đầu tiên sau đó là HD000001); đã thử làm hỏng code để chắc test bắt được. Đã chạy lệnh thật trong Docker trên bộ nháp: sai câu xác nhận thì không xoá gì
- [x] Hướng dẫn bán thật thêm phần 5 "Xoá dữ liệu thử"

**Giai đoạn 5: bộ chạy thật (phần A)**

- [x] Người dùng chọn thứ tự: A (bộ thật), rồi B (xoá dữ liệu thử), C (sao lưu WAL-G + kho S3) làm sau
- [x] `deploy/prod/`: Compose `app-managers-prod` dùng image đã build theo thẻ, cổng 443, không mở cổng DB, mạng `edge` (Caddy, app) và `data` (app, DB, không ra Internet), volume DB `external`, app chỉ đọc và bỏ mọi quyền Linux
- [x] App ngoài Development không khởi động khi `AllowedHosts` trống hoặc có `*` (`AllowedHostsGuard`, 4 test)
- [x] `scripts/new-shop-certificate.ps1`: chứng chỉ gốc 10 năm chỉ ký được IP nội bộ; chứng chỉ máy chủ 800 ngày, chạy lại để gia hạn hoặc đổi IP. Đã thử: ký lại dùng chung gốc, IP công cộng bị từ chối
- [x] [Hướng dẫn bán thật](huong-dan-ban-that.md): chuẩn bị máy, chứng chỉ, cài, cài chứng chỉ lên điện thoại, cập nhật, sao lưu tay tạm
- [x] Đã chạy thử bộ thật trên máy lập trình (cổng 9443, IP 127.0.0.1, DB trong bộ nhớ): migration, `/api/health`, Host lạ bị chặn 400, Caddy không tới được DB; sao lưu tay `pg_dump` đọc lại được. Chưa thử bằng IP Wi-Fi thật, điện thoại, tường lửa Windows

**Giai đoạn 4: báo cáo và bán khi mất mạng** ([kế hoạch](2026-12-07-ke-hoach-giai-doan-4.md), 23 điểm tự chốt ở mục 3 cần người dùng xem lại)

- [x] A1–A6: báo cáo 3 cấp M15–M17 có giá vốn, lợi nhuận gộp (chỉ chủ tiệm); M18 thêm Tuần này, Tháng trước, Toàn thời gian; M02 Tổng quan; M08 phần nợ
- [x] A7: xuất Excel (ClosedXML, MIT) báo cáo quỹ 3 sheet, doanh thu 3 cấp, công nợ, tồn kho; API `/exports` chỉ chủ tiệm
- [x] A8: M19 bảng xuất, trang in A4 (In hoặc lưu PDF từ hộp thoại in, tài liệu 1.26). Chưa thử với máy in và trình duyệt thật
- [x] B1, B2, B5: máy chủ nhận đơn ngoại tuyến (hoá đơn theo giờ bán hoặc đơn chờ xử lý), ghi đơn chờ (thu dư thành phiếu thu khác, thu thiếu cộng vào giảm cả đơn theo VNĐ), bỏ kèm lý do, gửi hộ
- [x] B3: React mở app khi không tới máy chủ bằng người đăng nhập lần trước; danh mục bán và hình thức thanh toán có bản sao trên máy; M06 lưu đơn chờ đồng bộ (mã tạm, giờ bán theo độ lệch đo được); tự gửi theo thứ tự bán
- [x] B4: M25 (Trên máy này, Chờ xử lý, Gửi hộ, Ghi thành hoá đơn, Bỏ), dải ngoại tuyến có số đơn chờ, chặn đăng xuất, số đơn chờ xử lý ở M02
- [x] B6: rà giai đoạn 4 bằng 5 agent, sửa 15 lỗi trong 6 commit ([rà soát](2026-12-07-ra-soat-giai-doan-4.md)); 5 câu hỏi cho chủ tiệm ở cuối file rà soát
- [ ] Thử NT21–NT25 bằng tay trên bộ thử với điện thoại thật: tắt máy chủ, đóng mở app, bán, bật máy chủ; hai máy cùng thu một đơn lưu tạm; điện thoại sai giờ 3 tiếng

### 06/12/2026

**Sửa giao diện sau khi chủ tiệm thử**

- [x] Danh sách theo trang ở máy tính (tài liệu 1.25, mục 8.4): M08 đơn hàng, M12 sổ quỹ, M21 khách, M23 tồn kho, lịch sử nhập xuất dùng thanh chuyển trang như M11, mỗi trang vừa một màn. API danh sách nhận `pageSize` (1–100, mặc định 50). M08, M12 trên máy tính bỏ tiêu đề ngày, thêm ngày giờ vào từng hàng. Mỗi hàng một dòng chữ, các cột thẳng. Điện thoại giữ Xem thêm; nhật ký M20 giữ Xem thêm. Chọn khách nợ ở M06 chỉ lấy trang đầu (`useCustomerSearch`). Chưa thử bằng trình duyệt thật

- [x] Thanh chuyển trang: ô chọn số trang thành ô gõ số (vừa 4 chữ số, căn giữa). Enter hoặc bấm ra ngoài thì chuyển; gõ quá số trang thì về trang cuối, gõ chữ hoặc để trống thì giữ trang đang xem

- [x] Thanh chuyển trang: mũi tên cách chữ; Đầu + Trước, Sau + Cuối ghép thành hai cụm liền viền; nút mờ chữ xám nền trang

- [x] Thanh chuyển trang M11: trên máy tính đứng yên một chỗ, trang cuối ít sản phẩm cũng không nhảy lên (danh sách luôn cao đủ một trang). Thêm câu "Đang xem 51–100 trong 151 sản phẩm"; máy tính câu bên trái, nút bên phải; điện thoại câu trên, nút dưới. Nút đang mờ bỏ nền cho rõ là không bấm được

- [x] Thanh chuyển trang (`shared/Pagination`, hiện chỉ M11 dùng): thêm nút **Đầu**, **Cuối** và ô chọn số trang để nhảy thẳng tới trang cần xem. Nút ở giữa, màn hẹp thì xuống hàng

- [x] M11 trên máy tính: danh sách sản phẩm vừa một màn, không cuộn. Số dòng mỗi trang tự tính theo chiều cao cửa sổ (`shared/useRowsThatFitScreen`), đổi cỡ cửa sổ thì tính lại; không vừa thì sang trang sau. Tên và mã dài cắt bớt bằng dấu "…" để mọi dòng cao bằng nhau. Điện thoại giữ 50 dòng mỗi trang và cuộn như cũ. Chưa thử bằng trình duyệt thật

- [x] M11 trên máy tính: nút **Thêm mới sản phẩm** lên góc phải trên cùng (trước đây nằm cuối danh sách dài, không thấy). Danh sách chia 50 sản phẩm mỗi trang, như M15, M21; trang giữ trên đường dẫn, đổi lọc thì về trang 1. Thanh chuyển trang dùng chung `shared/Pagination`
- [x] M11 trên máy tính: ô tìm và nút **Thêm mới sản phẩm** chung một hàng; ẩn chữ tiêu đề "Sản phẩm" vì menu trên đã tô đậm trang đang mở (trình đọc màn hình vẫn đọc, điện thoại vẫn hiện). Lớp `visually-hidden-on-desktop` dùng chung. Ô tìm bỏ nhãn chữ, có kính lúp bên trái (`search-field`). Hàng thư mục cuộn ngang (`filter-scroll`) thẳng mép với các hàng khác
- [x] Làm giống cho các màn khác: kính lúp (`shared/SearchIcon`) ở mọi ô tìm (M03, M08, M21, M23, chọn khách nợ). Máy tính: ẩn chữ tiêu đề M08, M12, M21, M23, M20 (menu trên đã tô đậm); nút chính lên cùng hàng ô tìm hoặc nút chọn kỳ (`list-page`, `list-page-action`) ở M11, M12, M21, M23
- [x] Máy tính: trang danh sách M08, M12, M21, M23 rộng bằng menu trên như M11 (trước đây chỉ 40–48rem, nửa phải màn trống). Trang form, chi tiết vẫn hẹp 40rem, thẳng mép trái với menu
- [x] Máy tính: chữ "Tổng quan" thẳng mép với nội dung trang, lề hai bên 1.5rem; mục menu đang mở bỏ gạch chân (còn nền nhạt, chữ đậm). Nút hành động không gãy dòng, nút chọn kỳ M12 rộng vừa chữ, hàng thư mục xuống hàng thay vì cuộn ngang
- [x] Máy tính M11: nút Đang bán, Ngừng bán cùng hàng thư mục, bên phải, có vạch ngăn như phần tài khoản trên menu
- [x] Máy tính M11, M23: hàng thư mục cuộn ngang lại (không xuống hàng), thanh cuộn mảnh cùng màu viền, đậm hơn khi rê chuột
- [x] M03, M11, M23: lăn bánh xe chuột thì hàng thư mục cuộn ngang; hết hàng thì trang cuộn như thường (`scrollHorizontallyWithWheel`)
- [x] Máy tính M23: nút lọc tồn cùng hàng thư mục, có vạch ngăn như M11; bố cục chung `.filter-row` ở `index.css`
- [x] Nút quay lại (`BackLink`): dấu ‹ to hơn, cách chữ, chữ đậm, có nền khi rê chuột

**Giai đoạn 3: rà giai đoạn (bước 12)**

- [x] Rà bằng 5 agent, sửa 14 việc ([rà soát](2026-12-06-ra-soat-giai-doan-3.md)). Đáng kể nhất: thu nợ chạy đua với huỷ phiếu thu nợ bỏ qua hoá đơn cũ nhất; màn huỷ hoá đơn thiếu tiền thu nợ sẽ hoàn; thu ngân đọc được tổng tiền hoá đơn nợ ngày trước qua API. M07, M09 hiện "Còn nợ"; nút ghi mờ khi mất mạng
- [x] Migration `TightenDebtReceiptChangeAndStockMovementIndex`. Chưa chạy trên bộ thử
- 720 test máy chủ, 430 test React qua; lint, kiểu, định dạng, build qua. Chưa mở trên trình duyệt hay điện thoại thật
- [x] Người dùng trả lời 4 câu hỏi: M08 phần nợ để giai đoạn 4; huỷ phiếu nhập khi đang tắt theo dõi và huỷ bán trước tồn ban đầu giữ như hiện tại; tắt rồi bật lại theo dõi thì tồn mới giữ nguyên. Tài liệu 1.24 (T47, T48): huỷ hoá đơn, phiếu nhập ghi trước lần bật gần nhất không đổi kho (`Product.TracksStockSince`). 723 test máy chủ qua

**Giai đoạn 3: kế hoạch**

- [x] Lập [kế hoạch giai đoạn 3](2026-12-06-ke-hoach-giai-doan-3.md), 12 bước; người dùng chốt 4 câu hỏi của rà giai đoạn 2 và dời xuất file quỹ, công nợ sang giai đoạn 4 (tài liệu 1.21, T41)
- [x] Q3 rà giai đoạn 2: giỏ hàng báo dòng có số lượng lẻ ở sản phẩm nay chỉ bán số nguyên, làm mờ Lưu tạm và Thanh toán đến khi sửa
- [x] Bước 1: số dư quỹ theo kỳ `GET /api/car-wash/funds/balances` (ba tab và từng quỹ, `FundBalances` theo 6.1 quy tắc 9, 16, 17; ví dụ 6.3 bằng unit test), sửa số dư ban đầu và ngày bắt đầu `PUT /funds/{id}/opening` có nhật ký; khoảng ngày M18 dùng chung `ReportPeriod`. Số dư ban đầu giới hạn ±999.999.999.999đ (giới hạn kỹ thuật của số JavaScript, tài liệu chưa ghi)
- [x] Bước 2: phiếu thu, chi, chuyển quỹ làm tay `POST /api/car-wash/fund-entries`, huỷ phiếu `POST /fund-entries/{id}/cancel` (chỉ chủ tiệm, có nhật ký). Chống ghi trùng dùng chung `IdempotencyCheck`: gửi lại cùng nội dung trả phiếu cũ, khác nội dung báo `IDEMPOTENCY_KEY_REUSED` kèm phiếu đã ghi (N31). Ghi phiếu lấy khoá cài đặt quỹ, nên không chạy đua với đổi ngày bắt đầu. Huỷ chuyển quỹ huỷ cả hai đầu; phiếu tự tạo từ đơn không huỷ tay. Số tiền tối đa 999.999.999.999đ như số dư ban đầu (T42)
- [x] Tài liệu 1.22: người dùng đồng ý giới hạn số tiền (T42) và chặn phiếu vào quỹ ngừng dùng (T43, mã `FUND_INACTIVE`); phiếu đã ghi ở quỹ đó vẫn huỷ được
- [x] Bước 3: giao dịch sổ quỹ M12 `GET /api/car-wash/fund-entries?scope=CASH|BANK_ACCOUNTS|TOTAL&from&to&fundId&kind&page` (mới nhất trước, 50 dòng mỗi trang, có phiếu đã huỷ, đánh dấu chuyển quỹ nằm trọn trong tab để hiện xám) và chi tiết phiếu `GET /fund-entries/{id}` (quỹ bên kia của chuyển quỹ, mã hoá đơn, người huỷ, phiếu tay hay tự tạo). Bốn số tổng vẫn lấy ở `/funds/balances`, nên lọc không đổi tổng
- [x] Bước 4: ghi nợ khi thanh toán, `debtCustomerId` trong `POST /orders/checkout` (F41; mục 4.3 bước 6). Thu ngân chỉ ghi nợ cho khách "Cho phép nợ" (`DEBT_NOT_ALLOWED`, NT17); chủ tiệm ghi nợ được cho mọi khách. Khách nợ phải còn dùng và có số điện thoại hoặc biển số (mục 4.8). Trả đủ mà vẫn bật Ghi nợ thì từ chối. Khoá khách trước khi khoá sản phẩm. Chi tiết đơn có `customerId`, `debtAmount`. Phần tính thanh toán trả số còn thiếu thay vì báo lỗi, giống bản React. Huỷ hoá đơn có nợ chỉ hoàn phần đã trả (NT16 dòng 01/12, 04/12); hoàn tiền thu nợ làm ở bước 5
- [x] Bước 5a: thu nợ `POST /api/car-wash/debt-receipts` (F42, M22, cả hai vai trò): trừ hoá đơn cũ nhất trước hoặc một hoá đơn, tiền mặt dư thì thối, chuyển khoản không vượt nợ; phiếu TN kèm phiếu thu quỹ PT trong một transaction; khoá các hoá đơn còn nợ rồi khoá khách; gửi lại cùng mã trả phiếu cũ. Chọn quỹ theo hình thức chuyển sang `Cashbook/ReceivingFunds` để thanh toán và thu nợ dùng chung. Thêm nhật ký `RECORD_DEBT` khi ghi nợ (mục 11.5, bước 4 còn thiếu)
- [x] Bước 5b: huỷ phiếu thu nợ `POST /debt-receipts/{id}/cancel` (chỉ chủ tiệm; 6.5 quy tắc 4): khoá hoá đơn → phiếu thu nợ → phiếu quỹ → khách, phiếu thu quỹ đi kèm bị loại ở ngày của phiếu, nợ tăng lại; không huỷ được nếu đã trừ vào hoá đơn đã huỷ. Huỷ hoá đơn (và Huỷ và tạo lại) hoàn cả phần thu nợ đã trừ vào hoá đơn, mỗi phân bổ một phiếu chi ở đúng quỹ (6.5 quy tắc 5, NT16 đủ ví dụ). Lý do huỷ phiếu dùng chung `CancelReasons`
- [x] Bước 5c: nợ của khách (F43 phần xem; M21). `GET /customers?search&filter=ALL|OWING&page` trả trang 50 khách kèm còn nợ, ngày nợ cũ nhất; tổng nợ chỉ chủ tiệm nhận (Q2). Chi tiết khách có hoá đơn còn nợ và lịch sử thu nợ. `GET /customers/phone-matches` để cảnh báo trùng số điện thoại (Q1, không chặn). Khách còn nợ không ngừng dùng được, không xoá trống cả số điện thoại lẫn biển số. React chỉ sửa để đọc dạng trang (trang đầu); Xem thêm, lọc và tổng nợ làm ở bước 10. 684 test máy chủ, 359 test React qua
- [x] Bước 6: phần tính kho `Inventory/StockLedger` (mục 6.6): tồn ban đầu theo số đếm (N29), nhập tính bình quân 4 số lẻ (`MoneyRounding.ToCostPrice`), bán theo giá vốn hiện có và cho tồn âm, kiểm kho không đổi giá vốn, huỷ phiếu nhập, huỷ bán cộng lại như một lần nhập. Mỗi lần đổi trả một biến động; hàng chưa theo dõi kho thì báo lỗi lập trình. Ví dụ 6.6 và N29 bằng unit test. NT26 cần luồng huỷ hoá đơn thật nên kiểm ở bước 7
- [x] Bước 7a: bật, tắt theo dõi kho `POST /products/{id}/start-stock-tracking`, `/stop-stock-tracking` (M11, chỉ tắt khi tồn bằng 0, `STOCK_NOT_EMPTY`); sản phẩm trả thêm `isStockTracked`, `stockQuantity`. Thanh toán trừ kho hàng đang theo dõi (`Sales/OrderStock`), tồn được âm. Huỷ hoá đơn và Huỷ và tạo lại cộng lại đúng biến động bán của hoá đơn đó, hàng đã tắt theo dõi thì không cộng (6.6 quy tắc 4, NT26 phần huỷ). Phiếu kho làm ở 7b
- [x] Bước 7b: phiếu kho `POST /stock-documents` (F45, F46, M24; chỉ chủ tiệm): nhập hàng (nhà cung cấp, "Trả tiền từ quỹ" tạo phiếu chi `STOCK_PURCHASE` khi tổng lớn hơn 0, quỹ phải còn dùng như T43), kiểm kho (số đếm cho phép 0, giá vốn giữ nguyên), tồn ban đầu (số đếm thực tế kể cả đã lỡ bán; một lần mỗi lần bật theo dõi, không có khi đã có phiếu nhập còn hiệu lực). Kiểm kho, tồn ban đầu gửi tồn sổ app đang thấy; tồn đổi thì `STOCK_CHANGED` kèm tồn mới; mỗi hàng một dòng. Huỷ phiếu nhập `POST /stock-documents/{id}/cancel`: trừ kho, bỏ khỏi giá vốn, huỷ phiếu chi đi kèm ở ngày của phiếu. Gửi lại cùng mã chỉ ghi một lần (NT19). NT18 phần tồn, giá vốn, NT26 đủ ví dụ. Quy tắc ô số lượng chuyển sang `Common/QuantityRules` để đơn và phiếu kho dùng chung. Sản phẩm có biến động kho cũng không xoá được (tránh lỗi khoá ngoại, giữ lịch sử). Xem phiếu, lịch sử nhập xuất làm ở bước 8. 707 test máy chủ, 359 test React qua
- [x] Bước 8: truy vấn kho, chỉ chủ tiệm. `GET /stock` (M23): hàng theo dõi kho kể cả ngừng bán, theo trang 50 (người dùng yêu cầu phân trang); tìm tên không dấu hoặc mã, lọc thư mục (cha gồm con), lọc Hết hoặc âm (tồn ≤ 0); giá trị tồn = làm tròn(tồn × giá vốn) (âm khi tồn âm); tổng giá trị tồn của mọi hàng, không đổi theo bộ lọc như tổng nợ M21. `GET /stock/{productId}/movements` (F44): lịch sử nhập xuất theo trang 50, kèm mã hoá đơn hoặc mã phiếu; hàng đã tắt theo dõi vẫn xem được. `GET /stock-documents/{id}`: chi tiết phiếu kho có dòng, phiếu chi đi kèm, lý do huỷ. `/sales/catalog` (M03, cả hai vai trò) thêm `stockQuantity`, trống với hàng không theo dõi kho, không có giá vốn. Gom hàm lấy họ tên người dùng của các lớp truy vấn về `Queries/UserNames`. 710 test máy chủ qua; React chưa đổi
- [x] Bước 9: React sổ quỹ, chỉ chủ tiệm. M12 `/cashbook`: chọn kỳ, ba tab, bốn số (cuối kỳ âm chữ đỏ kèm lời nhắc, ghi chú khi kỳ có số dư ban đầu), giao dịch theo ngày, lọc loại và quỹ không đổi bốn số, chuyển quỹ trong tab màu xám, phiếu huỷ gạch ngang; phiếu của hoá đơn mở M09, phiếu khác mở chi tiết. M13 `/cashbook/funds`: bốn số của tổng, tiền mặt, ngân hàng và từng quỹ, Xem giao dịch mở M12 lọc quỹ đó, Sửa số dư ban đầu (cho phép âm, có cảnh báo). Thêm, sửa, ngừng dùng tài khoản vẫn ở M20, M13 có liên kết sang. M14 `/cashbook/new`: Thu / Chi / Chuyển quỹ, chỉ quỹ đang dùng, gợi ý lý do chi, ghi lùi ngày, cảnh báo quỹ âm và số dư sau đó đổi; mỗi lần mở form một mã chống trùng, chưa rõ kết quả thì tự gửi lại 15 giây (`shared/api/sendUntilKnown`, M06 dùng chung `isResultUncertain`); mã đã ghi nội dung khác thì có liên kết Xem phiếu đã lưu. Chi tiết phiếu `/cashbook/entries/:id`: Huỷ phiếu kèm lý do cho phiếu tạo tay; phiếu tự tạo ghi "Muốn huỷ, hãy huỷ ..." theo loại. Xuất file (M19) để giai đoạn 4 (T41). 375 test React qua; lint, kiểu, định dạng, build qua. Chưa mở trên trình duyệt hay điện thoại thật
- [x] Bước 10a: React M21 phần nợ và M22 (F42, F43). M21: lọc Tất cả / Đang nợ, còn nợ và ngày nợ cũ nhất ở mỗi dòng, tổng nợ (chủ tiệm), Xem thêm theo trang; chi tiết có còn nợ, hoá đơn còn nợ (mở M09), lịch sử thu nợ, nút Thu nợ; chủ tiệm Huỷ phiếu thu nợ kèm lý do; số điện thoại trùng khách khác thì cảnh báo vàng. M22 `/customers/:id/collect`: trừ hoá đơn cũ nhất trước hoặc một hoá đơn, điền sẵn số nợ (mở từ M09 thì nợ của hoá đơn đó, xong về lại M09), tiền mặt dư thì hiện tiền thối, chuyển khoản không vượt nợ, còn nợ sau khi thu; tự gửi lại 15 giây bằng mã chống trùng; nợ vừa đổi thì báo và tải lại. Bảng huỷ kèm lý do dùng chung `shared/sheet/CancelReasonSheet` cho phiếu quỹ và phiếu thu nợ
- [x] Bước 10b: M09 hiện phần ghi nợ (kèm tên khách) và nút Thu nợ mở M22 kèm hoá đơn, cả hai vai trò; thu nợ xong về lại M09 kèm câu báo. Phiếu quỹ của đơn (chủ tiệm) mở chi tiết phiếu. Đơn không có số còn nợ nên hoá đơn đã thu hết nợ vẫn hiện nút; M22 báo "Hoá đơn này đã hết nợ"
- [x] Bước 10c: M06 Ghi nợ phần còn thiếu (F41, NT17): chỉ hiện khi có mạng và còn thiếu; bật thì bắt buộc chọn khách, hiện nợ cũ và nợ sau đơn này; thu ngân chỉ thấy khách "Cho phép nợ", chủ tiệm thêm được khách mới ngay đó (khách thu ngân thêm chưa được nợ nên thu ngân không có nút này). Nợ toàn bộ: xoá số tiền về 0, khoản 0đ không gửi. Đơn ghi nợ chưa rõ kết quả: "đơn đang chờ xác nhận, đừng thu tiền lần nữa" (chuyển vào M25 làm ở giai đoạn 4). 394 test React qua; lint, kiểu, định dạng, build qua. Chưa mở trên trình duyệt hay điện thoại thật
- [x] Bước 11a: M03 hiện số tồn của hàng theo dõi kho ("Còn 24,5 lít"), hết hoặc âm thì chữ đỏ nhưng vẫn thêm được, cả hai vai trò
- [x] Bước 11b: M23 `/inventory` (chỉ chủ tiệm): tìm, thư mục, lọc Hết hoặc âm, tổng giá trị tồn, Xem thêm theo trang; tồn âm chữ đỏ kèm "Hãy nhập hàng hoặc kiểm kho"; chưa có hàng theo dõi thì có nút mở M11. Lịch sử nhập xuất `/inventory/products/:id` mở hoá đơn hoặc phiếu kho. Tab thư mục của M11 tách thành `CategoryTabs` dùng chung
- [x] Bước 11c: M24 `/inventory/documents/new` (nhập hàng, kiểm kho, tồn ban đầu): chỉ chọn hàng đang theo dõi kho, mỗi hàng một dòng; số đếm cho phép 0; hàng không bán số lẻ thì báo; thành tiền, tổng xem trước bằng `calculations/quantity`; "Trả tiền từ quỹ" chỉ quỹ đang dùng, cảnh báo quỹ âm; tồn đổi giữa chừng (`STOCK_CHANGED`) thì hiện tồn mới, lần lưu sau dùng lại mã chống trùng; chưa rõ kết quả thì tự gửi lại 15 giây. Chi tiết phiếu `/inventory/documents/:id`: dòng hàng, phiếu chi đi kèm, Huỷ phiếu nhập kèm lý do; kiểm kho, tồn ban đầu không huỷ
- [x] Bước 11d: M11 trang sản phẩm có Bật theo dõi tồn kho (bật xong mở M24 tồn ban đầu của hàng đó), Tắt chỉ khi tồn bằng 0, Lịch sử nhập xuất; đang theo dõi thì ô giá vốn ở form sửa chỉ xem. Lệch so với tài liệu: công tắc đặt ở trang sản phẩm, không nằm trong form (bật, tắt gọi máy chủ ngay và mở M24, không chờ bấm Lưu). 421 test React qua; lint, kiểu, định dạng, build qua. Chưa mở trên trình duyệt hay điện thoại thật

**Giai đoạn 2, phần React (bước 9–13) và rà giai đoạn (bước 14)**

- [x] Bước 9: M03, M04, M05; đơn đang nhập lưu IndexedDB qua `DraftOrderProvider` bọc mọi trang (F38); M11 mở từ M03 lưu xong quay về đơn (F09)
- [x] Bước 10: M06 (các khoản theo quy tắc 13–15, tiền nhanh, đơn 0đ, mã lần thanh toán giữ trong đơn trên máy, mất kết nối thì tự hỏi lại 15 giây), M07
- [x] Bước 11: M08 (ba tab, tổng, tìm, lọc hình thức, Xem thêm, thu ngân chỉ hôm nay), M18 rút gọn (Hôm nay, Hôm qua, 7 ngày qua, Tháng này, Tuỳ chỉnh), M09 (huỷ đơn lưu tạm, huỷ hoá đơn có số hoàn theo quỹ, Huỷ và tạo lại)
- [x] Bước 12: M20 Hình thức thanh toán, Tài khoản (phần form của M13); M21 không nợ
- [x] Bước 13: service worker lưu vỏ app bằng `vite-plugin-pwa` 2.0.0 (MIT); không lưu `/api`
- [x] Bước 14: rà bằng 5 agent, sửa 13 việc ([rà soát](2026-12-06-ra-soat-giai-doan-2.md)). Đáng kể nhất: sửa giá dòng nhập giá khi bán đã lưu bị giữ giá cũ; đổi loại hình thức chạy đua với thanh toán; đăng xuất để lại thông tin khách trên máy
- [x] Migration `AddCashMethodFundCheckAndDraftsIndex`. Chưa chạy trên bộ thử
- 605 test máy chủ, 358 test React qua; lint, kiểu, định dạng, build qua
- Chưa kiểm tra: chưa mở giao diện trên trình duyệt hay điện thoại thật, chỉ có test jsdom

**Giai đoạn 2, phần máy chủ (bước 0–8), [kế hoạch](2026-12-06-ke-hoach-giai-doan-2.md)**

- [x] Người dùng chốt: R1 (repository), T13 thành T40 ở tài liệu 1.20 (thu ngân gửi lại thanh toán sang ngày sau vẫn nhận hoá đơn mình đã thu), T7 không ghi nhật ký, làm màn hình theo wireframe khi chủ tiệm chưa duyệt
- [x] Bước 0: `ICarWashRowLocks` (đơn FOR UPDATE; khách, sản phẩm FOR NO KEY UPDATE), `ICatalogQueries`; repository CarWash chỉ nạp và thêm
- [x] Bước 1: tài khoản nhận tiền, hình thức thanh toán (F16, F17): một tài khoản mặc định, tên không trùng (migration `AddCashbookNameIndexes`)
- [x] Bước 2: khách hàng (F40): tìm không dấu, theo số điện thoại, biển số; cho phép nợ, ngừng dùng chỉ chủ tiệm
- [x] Bước 3: `OrderPricing`, `PaymentSettlement` (C#) và `priceOrder`, `settlePayment`, `parseQuantity` (React) chung bộ ví dụ 6.2
- [x] Bước 4: `/api/car-wash/sales/catalog`, `/sales/payment-options`, không có giá vốn, số tài khoản, số dư
- [x] Bước 5: Lưu tạm theo N32 (gửi lại giống hệt thì thành công, khác thì theo phiên bản), mở lại, huỷ đơn lưu tạm
- [x] Bước 6: thanh toán theo 4.3 (`CheckoutPolicy`), phiếu thu mỗi khoản; NT04, NT14, F15, F19, F20 qua với PostgreSQL thật
- [x] Bước 7: danh sách M08 ba tab, tổng, tìm, lọc hình thức; thu ngân chỉ hôm nay (kiểm tra ở máy chủ)
- [x] Bước 8: huỷ hoá đơn có phiếu chi hoàn tiền, Huỷ và tạo lại; NT09, NT13, N33 qua
- [x] Sửa test: container PostgreSQL của test cho 500 kết nối (lỗi chập chờn trước đó do hết kết nối)
- 598 test máy chủ qua. Lệch so với tài liệu: dòng mới gửi đơn giá khác giá hiện tại thì bị từ chối (`PRICE_CHANGED`); thanh toán gửi số phải trả, khác số máy chủ tính thì từ chối (`AMOUNT_MISMATCH`). Ghi ở kế hoạch mục 4
- Để sau: cảnh báo "quỹ sẽ âm" khi huỷ hoá đơn cần số dư quỹ (giai đoạn 3); sắp xếp thứ tự hình thức thanh toán ở M20


**Làm theo câu trả lời rà soát giai đoạn 1**

- [x] Người dùng chốt (tài liệu 1.19): T36 thay T21, chặn theo (địa chỉ, tên đăng nhập) 10 lần trong 15 phút, mọi tên từ một địa chỉ 60 lần; T37 giá vốn 4 số lẻ, dấu phẩy là số lẻ; T38 giảm 0 coi như không giảm; T39 thu thiếu khi giảm % đổi sang giảm VNĐ. Mức 60 lần do Claude đề xuất, đổi được
- [x] T36: kiểm tra trong endpoint đăng nhập, đổi mật khẩu (cần tên trong body); bỏ middleware rate limiter
- [x] Nhật ký theo 11.5: `LOGIN` (người đó, kèm mã và tên máy), `TEMPORARILY_LOCK_USER` (hệ thống, một dòng khi lần sai làm khoá tạm, ở M01 hoặc đổi mật khẩu). Tên không có thật không ghi vì không có bản ghi người dùng. `IAuditLogger` thêm `LogByUser`, `LogBySystem`
- [x] T38: máy chủ bỏ giảm 0 khi lưu sản phẩm; form xem trước "không giảm". DB thử không có sản phẩm giảm 0
- 477 test máy chủ, 228 test React qua; lint, kiểu, định dạng qua
- Chưa kiểm tra trên bộ thử bằng phiên đăng nhập thật: màn nhật ký hiện Đăng nhập, Khoá tạm

**Bước 10: rà giai đoạn 1, [kết quả](2026-12-06-ra-soat-giai-doan-1.md)**

- [x] Gọi song song `code-reviewer`, `security-auditor`, `business-rules-reviewer`, `database-reviewer`, `ui-reviewer` trên toàn bộ code từ `b13c862`. Không có lỗi Nghiêm trọng; quét NuGet, npm không có lỗ hổng
- [x] Sửa 23 nhận xét, mỗi việc một commit. Lỗi đáng kể nhất: giá vốn gõ "185.000" lưu thành 185đ; vi phạm ràng buộc đã biết ra 500 thay vì `Conflict`; form sản phẩm thoát không hỏi sau lần lưu lỗi
- [x] Migration `KeepPendingOrderPayloadVerbatim` (`json` theo 9.3), `AddAuditLogCreatedAtIndex`. Đã chạy trên bộ thử
- [x] Ghim `postgres:17-trixie` ở compose và Testcontainers (DB thử đang chạy trên Debian 13; agent đề xuất bookworm là sai)
- 470 test máy chủ (thêm 15), 226 test React (thêm 15) qua; lint, định dạng, build qua
- Chưa kiểm tra: giao diện mới (nút Lưu dính, thẻ thư mục bấm cả thẻ, viền focus) chưa mở trên trình duyệt hay điện thoại thật, chỉ có test jsdom
- 5 câu hỏi và một lệch thiết kế chờ người dùng chốt

### 05/12/2026

**Bước 9: làm tròn, giá sau giảm, sản phẩm (M11), [kế hoạch](2026-12-05-buoc-9-san-pham.md)**

- [x] Người dùng chốt (tài liệu 1.18): bật Nhập giá khi bán thì xoá giảm giá mặc định khi lưu (T34); công tắc Theo dõi tồn kho chỉ hiện từ giai đoạn 3 (T35); ô Giá vốn làm ngay để đơn giai đoạn 2 có giá vốn; máy tính dạng bảng, form trang riêng
- [x] 9b: `MoneyRounding` (nửa đồng làm tròn lên, file duy nhất tắt RS0030, AM0002); `ProductPricing` tính giá sau giảm, chặn giá ngoài 0–999.999.999, giảm VNĐ quá giá bán, giảm % quá 2 số lẻ
- [x] 9c: React `src/calculations/` tính bằng `BigInt`; C# và Vitest đọc chung `moneyExamples.json` (ví dụ 6.2, biên làm tròn)
- [x] 9d: migration `AddProductPriceChecks`: giá bán ≤ 999.999.999, giảm VNĐ ≤ giá bán, nhập giá khi bán thì không có giảm giá. Đã chạy trên bộ thử
- [x] 9e: API `/api/car-wash/products` chỉ chủ tiệm: danh sách, xem, thêm (mã SP từ `counters`), sửa, ngừng bán, bán lại, xoá khi chưa có trong đơn nào (khoá dòng rồi mới kiểm tra). Thêm, sửa lấy khoá cây thư mục: bỏ khoá thì test "thêm sản phẩm cùng lúc xoá thư mục" ra lỗi 500. Phần trăm, giá vốn đi dạng chuỗi (K5): gửi số bị từ chối. Nhật ký `CREATE_PRODUCT`, `UPDATE_PRODUCT` (chỉ trường đổi), `DELETE_PRODUCT`
- [x] 9f React M11: tìm không dấu hoặc mã, tab thư mục có thư mục con, lọc Đang bán/Ngừng bán (lọc nằm trên đường dẫn); form có giá sau giảm xem trước, cảnh báo vàng trùng tên, ghi chú đổi giá, hỏi lại khi thoát chưa lưu, Lưu và thêm tiếp giữ thư mục; trang sản phẩm có Ngừng bán/Bán lại, Xoá chỉ khi chưa có trong đơn. M10 bấm tên thư mục mở M11 lọc sẵn. Nút Xoá có hỏi lại chuyển sang `shared` dùng chung
- [x] 9g: màn nhật ký hiện việc, trường sản phẩm bằng chữ; tiền 280.000đ, phần trăm, giá vốn dấu phẩy
- 455 test máy chủ (thêm 68), 211 test React (thêm 67) qua; lint, định dạng, build qua
- Đã chụp bằng Chrome với API giả (bản build): 360 px chữ 130% không tràn ngang; 1.200 px các cột thẳng hàng. Chrome headless không hẹp hơn 500 px, nên 360 px chụp bằng cách giới hạn bề rộng trang
- Khác kế hoạch, có lý do: sửa sản phẩm luôn lấy khoá cây thư mục (không chỉ khi đổi thư mục), cho đơn giản; trạng thái đổi bằng nút riêng, `PUT` không đổi trạng thái; kiểu giảm, trạng thái ở `Application` là chuỗi hằng vì `Api` không tham chiếu `Domain`
- Chưa kiểm tra: M11 với phiên đăng nhập thật (không có mật khẩu bộ thử), nên chưa tạo sản phẩm mẫu bằng màn hình trên bộ thử
- `npm test` lại báo cả 24 file lỗi "no tests" một lần, ngay sau khi chạy `vitest run` một thư mục; chạy lại thì qua (giống bước 8)

**Bước 8: thư mục 2 cấp (M10), [kế hoạch](2026-12-05-buoc-8-thu-muc.md)**

- [x] Người dùng chốt T32, T33 (tài liệu 1.17): sắp xếp bằng Lên trên, Xuống dưới trong ⋯, không kéo thả; ẩn cha thì con không hiện ở M03 nhưng giữ trạng thái riêng
- [x] 8b: mọi tên chuẩn hoá Unicode NFC trước khi kiểm tra độ dài, trùng tên (việc treo từ bước 3)
- [x] 8c: tên chính sách `Owner` chuyển sang `AppManagers.Shared` để module dùng được
- [x] 8d: migration `CaseInsensitiveCategoryNames`: chỉ mục không trùng tên thư mục dùng collation ICU `case_insensitive` ("nhớt" trùng "Nhớt", "Nhot" khác). Đã chạy trên bộ thử
- [x] 8e: API `/api/car-wash/categories` chỉ chủ tiệm: danh sách (kèm số sản phẩm đang bán), thêm, đổi tên, chuyển thư mục cha, ẩn, hiện, lên, xuống, xoá. Mọi việc ghi lấy một khoá cho cả cây thư mục rồi mới đọc; bỏ khoá thì 2 test song song đỏ (trùng tên thành lỗi 500; thành 3 cấp). Xoá bị chặn khi đã từng bán (cả khi là thư mục cha của dòng hàng), còn con, còn sản phẩm (kèm số sản phẩm). Nhật ký `CREATE_CATEGORY`, `UPDATE_CATEGORY`, `REORDER_CATEGORY`, `DELETE_CATEGORY`
- [x] 8f–8g React: M10 danh sách cây 2 cấp, trang ⋯ (Đổi tên, Chuyển thư mục cha, Ẩn/Hiện, Lên trên, Xuống dưới, Xoá có hỏi lại), thêm thư mục. Nhật ký ghi thêm tên thư mục cha, màn nhật ký hiện chữ tiếng Việt. `httpClient` có DELETE; `ApiError` giữ trường kèm lỗi (`productCount`)
- 387 test máy chủ (thêm 56), 144 test React (thêm 24) qua; lint, định dạng, build qua
- Đã chụp bằng Chrome với API giả (bản build): 360 và 1.200 px, chữ 100% và 130%: không tràn ngang, mọi nút, liên kết từ 48 px
- Khác kế hoạch, có lý do: sắp xếp là hai API `move-up`, `move-down` cho một thư mục thay cho gửi cả danh sách thứ tự: không cần mã lỗi "danh sách đã cũ", nhật ký ghi đúng thư mục được chuyển
- Chưa kiểm tra: M10 với phiên đăng nhập thật (không có mật khẩu bộ thử). Bấm dòng thư mục chưa mở M11 (bước 9)
- `npm test` lại báo cả 18 file lỗi mà không chạy test nào ("Vitest failed to find the current suite" ở `src/test/setup.ts`), hai lần, đều ngay sau khi chạy `vitest run` một thư mục; chạy lại thì qua. Chưa rõ nguyên nhân

**Bước 7: cài đặt, người dùng, nhật ký (M20), [kế hoạch](2026-12-05-buoc-7-cai-dat-nguoi-dung.md)**

- [x] Tách họ tên người dùng (T26, tài liệu 1.15): `last_name` (có thể trống), `first_name`; migration `SplitUserDisplayName` chép tên cũ (chữ cuối là tên). Nút tài khoản có chữ cái đầu và tên cho cả hai vai trò (T27)
- [x] Người dùng chốt T28–T31 (tài liệu 1.16): sửa chỉ họ tên và vai trò; chủ tiệm không tự khoá, tự hạ vai trò, tự đặt lại mật khẩu; mật khẩu đặt lại gõ hai lần; nhật ký lọc theo khoảng ngày và người
- [x] 7b–7d máy chủ: thông tin tiệm (nhật ký chỉ ghi trường đổi), tên tiệm mở cho M01; quản lý người dùng; nhật ký 50 dòng một trang, trang sau tiếp từ id cuối nên không trùng, không sót. Mọi API phải khai mở, cần đăng nhập hay chỉ chủ tiệm. Khoá, hạ vai trò: khoá dòng mọi chủ tiệm đang hoạt động theo id rồi đếm (bỏ khoá thì test đỏ). Khoá, đặt lại mật khẩu kết thúc mọi phiên của người đó trong cùng transaction
- [x] 7e–7g React: khung M20 (điện thoại mỗi mục một trang, máy tính danh mục trái); thông tin tiệm; người dùng (danh sách, thêm, chi tiết, sửa, khoá có hỏi, mở khoá, đặt lại mật khẩu); nhật ký (lọc, Xem thêm, "Trường: cũ → mới" bằng chữ tiếng Việt). Hình thức thanh toán, quỹ báo giai đoạn 2. Thêm TanStack Query (MIT)
- [x] 7h review (`code-reviewer`, `security-auditor`, `database-reviewer`, `ui-reviewer`). Máy chủ: kiểm tra lại người làm vẫn là chủ tiệm đang hoạt động sau khi khoá dòng; enum gửi dạng số bị từ chối (trước đây thành lỗi 500); ngày cực nhỏ, cực lớn ở bộ lọc nhật ký không tràn; che mật khẩu khi in yêu cầu; `Down` của migration họ tên cắt 100 ký tự. Giao diện: nút quay lại ở mọi trang con; nút chính cuối danh sách, cố định trên menu dưới ở điện thoại; Khoá xa nút Sửa; thêm xong mở trang người vừa thêm; câu báo thành công trình đọc màn hình đọc được, tải lại không hiện lại; focus về đúng nút sau khoá, huỷ; sửa tên của mình thì nút tài khoản đổi tên ngay; tải lại lỗi vẫn giữ dữ liệu cũ; nhật ký vẫn xem được khi không tải được danh sách người dùng; ô mật khẩu mới dùng chung cho ba form
- 331 test máy chủ, 120 test React qua; lint, định dạng, build qua. Migration họ tên đã chạy trên bộ thử; bộ thử đã dựng lại với bản mới, `/api/settings/shop-name` trả đúng tên
- Chưa kiểm tra: thử M20 bằng tay với phiên đăng nhập thật và chụp bố cục 360, 1.200 px, chữ 130% sau lần sửa review

**Sửa menu ngang của chủ tiệm (T20, người dùng yêu cầu)**

- [x] Bỏ nút tên người dùng ở góc phải; thay bằng mục "Thêm ▾" như menu dưới trên điện thoại. Bấm mở: tên người đang đăng nhập (chỉ để xem), Đổi mật khẩu, Đăng xuất. Vì sao: nút tên không cho biết bấm vào để làm gì, và chiếm chỗ làm chữ menu xuống hàng
- [x] Chữ mỗi mục menu ngang luôn trên một dòng; màn hẹp hoặc chữ 130% thì cả mục xuống hàng sau
- 86 test React qua; lint, định dạng, build qua. Chưa xem lại bằng trình duyệt ở 1.200 px, chữ 130%
- [x] Sửa tiếp bố cục menu ngang (người dùng báo menu xuống 2 hàng, Tạo đơn hàng rơi xuống dưới): luôn một hàng; các mục xem bên trái; Tạo đơn hàng và Thêm (có vạch ngăn) bên phải. Bề rộng menu và nội dung là `80rem` thay cho 1.200 px, để máy đặt chữ to vẫn đủ chỗ. Quá chật thì các mục xem cuộn ngang, Tạo đơn hàng ghim ở mép phải nên luôn thấy
- Đã chụp bằng Chrome trang tĩnh dùng CSS đã build: 1.200 và 1.920 px, chữ 100% và 130%. Chỉ có 1.200 px chữ 130% là "Cài đặt" khuất sau nút, phải kéo ngang. Chưa xem với phiên đăng nhập thật

**Bước 6, việc 6g: review (`code-reviewer`, `security-auditor`, `database-reviewer`, `ui-reviewer`)**

- Không có lỗi Nghiêm trọng, Cao. Đã kiểm tra lại từng điểm với code và tài liệu. `dotnet list package --vulnerable`, `npm audit`: 0 lỗ hổng
- [x] **Máy chủ:** đổi mật khẩu kiểm tra mật khẩu cũ rồi mới băm mật khẩu mới (thử sai không tốn công băm hai lần); mật khẩu cũ quá 128 ký tự coi là sai, không băm. Mã cài đặt viết hoa hay thường là một máy. Đăng xuất mở cho người chưa đăng nhập: phiên đã hết vẫn xoá cookie, trả 204 (React không chớp câu "phiên đã hết"); vẫn phải có `Origin` đúng
- [x] **Dọn code:** ghi và đọc claim ở một lớp `SessionClaims`; hằng cho mã lỗi và tên việc nhật ký; `IUnitOfWork` có bản không trả kết quả (bỏ `return true`); lệnh `init`, `reset-password` lấy độ dài mật khẩu từ hằng
- [x] **Test:** hai người khác nhau đăng nhập lần đầu cùng lúc trên một máy chỉ tạo một thiết bị (bỏ khoá theo mã cài đặt thì đỏ 3/3; test cũ dùng một người nên không bắt được); băm lại mật khẩu có mã băm cũ; đăng xuất không có phiên; Đăng xuất phía React (xong, đang gửi, lỗi)
- [x] **Giao diện:** lỗi dưới ô vẽ xong rồi mới đưa focus để trình đọc màn hình đọc kèm lỗi; bị đưa về M01 thì focus lên tiêu đề; nút tên người dùng đọc là "Tài khoản ..."; Tab ra khỏi menu tài khoản thì đóng; nút Đăng xuất mờ khi đang gửi; gợi ý sát ô
- 266 test máy chủ, 84 test React qua; lint, định dạng, build qua. Đã thử với bộ thử: đăng xuất không có cookie trả 204 và xoá cookie, thiếu `Origin` trả 403; bố cục 360, 1.200, 1.280 px, chữ 130% vẫn ổn
- Không sửa, có lý do: số 5 lần, 15 phút, 8, 128 ký tự viết trong câu báo của React vì câu lấy đúng từ M01; đổi quy tắc thì sửa cùng `errorMessages.ts`. Chưa gửi tên thiết bị (để M20). Migration `LowerCaseUsernames` không sửa (đã chạy trên bộ thử; không cập nhật `updated_at` là chấp nhận được). Chưa dọn phiên hết hạn (9.3 không yêu cầu). Gọi API chưa có giới hạn thời gian chờ (xem lại khi làm thanh toán, giai đoạn 2). Màn kiểm tra phiên không có router nên không vẽ được "không có quyền", nhưng `/api/auth/me` không trả 403
- Để giai đoạn 2: 401 giữa chừng cũng phải xoá dữ liệu bán hàng trên máy như khi đăng xuất (trừ đơn chờ); đổi mật khẩu, phiên hết cũng xem lại việc nạp lại trang khi có bộ nhớ đệm
- [x] Người dùng chốt ngày 05/12 (tài liệu 1.14, T21–T25): giới hạn theo máy gửi; đổi mật khẩu sai tính vào 5 lần sai; tên không có thật cũng đếm 5 lần (đếm trong bộ nhớ); nút chính form ngắn theo form; dải mất mạng đổi câu tạm đến giai đoạn 4
- [x] Đã làm T21–T25: máy chủ chặn một máy quá 10 lần đăng nhập hoặc đổi mật khẩu trong 15 phút (429 `TOO_MANY_ATTEMPTS`, bộ giới hạn có sẵn của ASP.NET Core, chia theo địa chỉ máy sau Caddy); đổi mật khẩu sai mật khẩu hiện tại tính vào 5 lần sai, đúng thì đếm lại; tên không có thật đếm 5 lần trong bộ nhớ rồi báo khoá tạm giống tên có thật (quy tắc khoá dùng chung `FailedLogins`); dải mất mạng ghi "Đang ngoại tuyến. Kiểm tra kết nối mạng." đến giai đoạn 4. 272 test máy chủ, 86 test React qua. Đã thử trên bộ thử: lần thứ 11 trả 429 (máy lập trình bị chặn đăng nhập bộ thử 15 phút sau lần thử này)
- Giới hạn đếm cả lần đăng nhập đúng; khởi động lại app thì bộ đếm tên không có thật và bộ giới hạn về 0. Lên VPS phải xem lại mức 10 lần vì các máy của tiệm có thể chung một địa chỉ

**Bước 6, việc 6f: màn đăng nhập M01, đổi mật khẩu, đăng xuất, menu tài khoản**

- [x] Mở app thì hỏi `/api/auth/me`: chưa đăng nhập hiện M01, đã đăng nhập vào app theo vai trò trong phiên (bỏ vai trò cố định). Không tới được máy chủ thì báo mất mạng, có Thử lại
- [x] M01: hai ô không trống, báo dưới từng ô; câu sai, khoá tạm, bị khoá đúng M01; nút Hiện/Ẩn mật khẩu; Quên mật khẩu chỉ hướng dẫn (16.6); đang gửi thì khoá nút. Đăng nhập xong vào Tổng quan (M02)
- [x] Mã cài đặt máy: UUID giữ trong localStorage, giữ qua đăng xuất
- [x] 401 ở bất kỳ API nào: về M01, báo "Phiên đăng nhập đã hết" (mục 3.3, không phải đăng xuất). 403 `FORBIDDEN` hiện trạng thái không có quyền; 403 khác mã (khoá tạm) vẫn là lỗi có câu riêng
- [x] Đổi mật khẩu (`/account/password`): mật khẩu hiện tại, mới, nhập lại; lỗi máy chủ báo dưới đúng ô; xong về M01, nhắc đăng nhập bằng mật khẩu mới. Độ dài do máy chủ kiểm tra, React chỉ ghi gợi ý
- [x] Đăng xuất là nút ở cuối "Thêm" và "Tài khoản tôi"; xong thì nạp lại trang để bỏ dữ liệu của người cũ. Phiên đã hết ở máy chủ thì coi như đã đăng xuất
- [x] T20: chủ tiệm có tên người dùng ở góc phải menu ngang, bấm mở Đổi mật khẩu, Đăng xuất; Esc hoặc bấm ra ngoài thì đóng. Thu ngân giữ "Tài khoản tôi" theo 3.2
- 80 test React qua (thêm 33); lint, định dạng, build qua
- Đã thử bằng Chrome với bộ thử: đăng nhập tên không có thật thì máy chủ thật trả đúng câu M01 (qua kiểm tra `Origin`, mã cài đặt). Bố cục sau đăng nhập xem bằng phiên giả: 360, 1.200, 1.280 px, chữ 100% và 130% không tràn ngang, vùng bấm từ 48 px. Chưa đăng nhập thật được vì không có mật khẩu bộ thử; chưa thử đổi mật khẩu, đăng xuất với máy chủ thật
- Khác tài liệu, có lý do: thêm ô "Nhập lại mật khẩu mới" (tránh tự khoá mình vì gõ nhầm, lệnh `reset-password` cũng hỏi hai lần); nút chính của M01 và Đổi mật khẩu nằm theo form, không cố định dưới (8.3) vì form ngắn, cố định dưới sẽ bị bàn phím che; M01 chưa hiện tên tiệm vì chưa có API (bước 7)
- `/favicon.ico` trả 404 (có từ bước 1, chưa có biểu tượng app)

**Bước 6, phần máy chủ (6a–6e): đăng nhập, phiên, quyền**

- [x] Người dùng chốt: T4 chỉ báo "đã bị khoá" khi mật khẩu đúng; T6 người khác đăng nhập cùng máy thì phiên cũ kết thúc; T19 tên đăng nhập không phân biệt hoa thường (lưu chữ thường, có CHECK, migration `LowerCaseUsernames`); T20 menu ngang có tên người dùng góc phải mở Đổi mật khẩu, Đăng xuất (làm ở 6f)
- [x] 6a: sai 5 lần liên tiếp khoá 15 phút; hết khoá hoặc đặt lại mật khẩu thì đếm lại; mật khẩu tối đa 128 ký tự
- [x] 6b: `LoginService` khoá dòng người dùng (bậc 7), lưu lần sai rồi mới báo lỗi; tên không có vẫn băm để tốc độ trả lời như nhau. Thiết bị mã `TB000001` từ bộ đếm TB, khoá theo mã cài đặt (bậc 1). Phiên: mã ngẫu nhiên 256 bit, chỉ lưu SHA-256, hết hạn sau 30 ngày không dùng, ghi lần dùng cuối tối đa 5 phút một lần
- [x] 6c: đổi mật khẩu (hỏi mật khẩu hiện tại), đặt lại mật khẩu; cả hai kết thúc mọi phiên, ghi nhật ký `CHANGE_PASSWORD`, `RESET_PASSWORD` không có mật khẩu
- [x] 6d: cookie `__Host-session` (HttpOnly, Secure, SameSite=Lax); mặc định mọi API phải đăng nhập, chỉ `/api/health`, `/api/auth/login` mở (có test); 401, 403 là ProblemDetails có `code`; yêu cầu ghi phải có `Origin` của chính trang; lỗi nghiệp vụ đổi sang mã HTTP ở một chỗ; JSON enum chữ hoa (`OWNER`). API: `POST /api/auth/login`, `POST /api/auth/logout`, `GET /api/auth/me`, `POST /api/auth/change-password`
- [x] 6e: lệnh `reset-password`. Đã thử trên bộ thử: tên không có thì từ chối, hai lần nhập khác nhau thì dừng. Chưa thử đặt lại thật trên bộ thử (để không đổi mật khẩu chủ tiệm đang dùng)
- 262 test qua (thêm test đăng nhập song song: bỏ khoá dòng thì đỏ). Migration đã chạy trên bộ thử
- Khác với kế hoạch, có lý do: người chưa đăng nhập gửi sai phương thức nhận 401 thay vì 405 (không dò được API có thật); đã đăng nhập vẫn 405. Đăng nhập không ghi nhật ký (F36 chỉ yêu cầu ghi thay đổi)
- Cần review ở 6g: khoá tạm hiện câu "sai 5 lần" cho cả người lạ đã thử sai 5 lần với một tên, nên người lạ biết tên đó có thật (M01 yêu cầu câu này); chưa giới hạn số lần đăng nhập theo địa chỉ máy


**Số dùng Be Vietnam Pro, nút bo góc 12 px; commit header CSP**

- [x] Người dùng chọn giữ Be Vietnam Pro cho cả số, căn phải (cách 2). Tài liệu lên 1.13: T17 sửa 8.2, T18 thêm bo góc 12 px vào 8.3 (người dùng yêu cầu)
- [x] Biến `--radius` (12 px) dùng chung cho nút, nút Tạo đơn, mục menu (cả nền mục đang mở), thẻ danh sách, khung tải. Bỏ `tabular-nums` vì phông này không có chữ số rộng đều
- [x] Header CSP, `Permissions-Policy`, `Cross-Origin-Opener-Policy`: `SecurityHeadersTests` 4/4 qua với Docker
- Lint, định dạng, 47 test React, build qua. Chưa xem lại bằng Chrome sau khi đổi bo góc (chỉ đổi độ bo, không đổi kích thước)

**Bước 5: vỏ React**

- [x] 5a: `httpClient` chỉ gọi `/api/...`; mọi lỗi thành `ApiError` có `code`, lỗi theo trường; mã phía React `NETWORK_UNAVAILABLE`, `INVALID_RESPONSE` (đã thêm vào từ vựng); câu tiếng Việt ở `errorMessages.ts`
- [x] 5b: `ScreenState`, `ScreenStateView` đủ trạng thái mục 7.0 (tải quá 10 giây có Thử lại); dải vàng ngoại tuyến theo `navigator.onLine`
- [x] 5c: kiểu chung mục 8 (màu, cỡ chữ theo rem, nút 48 px)
- [x] 5d: menu theo vai trò mục 3.2 (dưới 1.200 px menu dưới, từ 1.200 px menu ngang); mục chưa làm báo giai đoạn sẽ có; thu ngân mở mục của chủ tiệm thấy không có quyền; tạm cố định vai trò chủ tiệm đến bước 6 (người dùng chọn). Gói react-router 8.5.3 (MIT); TanStack Query để khi có dữ liệu (người dùng chọn)
- [x] 5e: ESLint chặn import sai chiều (`shared` không dùng `app`, `features`; `features` không dùng `app`; `auth`, `settings` không dùng `car-wash`), mỗi luật có ca thử
- [x] 5f: review (`code-reviewer`, `security-auditor`, `ui-reviewer`): không có lỗi Nghiêm trọng, Cao. Đã sửa: huỷ bằng signal không báo nhầm mất mạng; đường dẫn kiểm tra lại sau khi chuẩn hoá `..`; Thử lại khi đang tải đếm lại 10 giây; trình đọc màn hình nghe được trạng thái tải, mất mạng, tên trang mới (tên tab, focus tiêu đề); trang lỗi chung không lộ chi tiết; menu dưới cách nhau 8 px, chừa vùng an toàn iPhone; focus không bị menu che; số không bị ngắt dòng; test mục menu nào cũng mở được với vai trò đó; `engines.node` ≥ 22.22
- Đã thử bằng Chrome (playwright-core ở thư mục tạm, không vào repo): 360, 1.199, 1.200, 1.280 px, chữ 100% và 130%: không tràn ngang, vùng bấm từ 48 px, menu dưới cách nhau từ 8 px; bản build chạy dưới CSP không có vi phạm. Chưa thử điện thoại thật (bước 10), chưa nghe thử TalkBack, VoiceOver
- 47 test React qua; lint, định dạng, build qua. `npm audit`: 0 lỗ hổng
- Hai lần `npm test` báo cả 5 file lỗi mà không chạy test nào, ngay sau khi tắt máy chủ xem thử; chạy lại đều qua, chưa tái hiện được
- Không sửa, có lý do: mục Thêm chưa sáng khi ở trang con (chờ có trang thật); trạng thái "có dữ liệu cũ khi mất mạng" (7.0, "Cập nhật lúc") thêm khi làm M02, M12
- **Chờ người dùng trả lời:**
  1. Menu ngang của chủ tiệm (3.2) không có Thư mục, Đổi mật khẩu, Đăng xuất: thêm "Tài khoản tôi" hoặc "Thêm"?
  2. App tắt mà Caddy còn chạy (502, 503): coi là mất kết nối máy chủ (ảnh hưởng hàng chờ ngoại tuyến giai đoạn 4) hay lỗi máy chủ như hiện tại?
  3. Dải vàng "Đơn sẽ lưu trên máy này" (7.0) đúng từ giai đoạn 4; giai đoạn 2–3 có đổi câu tạm không?
  4. Khoảng cách 8 px (8.3) có áp cho thanh menu dưới không (hiện đã áp)?

**Đổi phông chữ sang Be Vietnam Pro (người dùng yêu cầu)**

- [x] Sửa mục 8.2, tài liệu lên 1.12 (T16); người dùng đồng ý sửa và chọn đóng gói phông cùng app
- [x] Gói `@fontsource/be-vietnam-pro` 5.3.0 (OFL-1.1, còn bảo trì); lấy độ đậm 400, 500, 600, 700; trình duyệt chỉ tải bộ chữ Latin, tiếng Việt cần dùng; chưa tải xong thì dùng phông của thiết bị
- Đã thử bằng Chrome: chữ hiện bằng Be Vietnam Pro, không vi phạm CSP, không tràn ngang ở 360 px, chữ 130%. Lint, định dạng, 47 test, build qua
- [x] Đã chốt (người dùng chọn cách 2): số cũng dùng Be Vietnam Pro, căn phải, cột số chỉ gần thẳng. Xem mục "Số dùng Be Vietnam Pro" ở trên

**Bước 4, việc 4g: review (`code-reviewer`, `security-auditor`, `database-reviewer`, `business-rules-reviewer`)**

- Không có lỗi mức Nghiêm trọng, Cao. Đã kiểm tra lại từng điểm với code và tài liệu
- [x] **Ghi dữ liệu:** lần chạy hỏng không để lại entity chờ lưu, nên chạy lại sau deadlock không ghi hai lần (test đỏ khi bỏ phần sửa); thay đổi làm trước transaction bị từ chối; `SaveChangesAsync` ngoài transaction bị từ chối; dừng sau đúng 3 lần deadlock, lỗi khác không chạy lại
- [x] **Bảo mật:** in request `init` không lộ mật khẩu; mã băm không vào JSON nhật ký; PBKDF2 210.000 vòng (mức OWASP); ô mật khẩu bỏ qua phím điều khiển, cảnh báo khi chữ có thể hiện ra
- [x] **Test:** so đủ 16 sản phẩm với bảng 9.5; quỹ bắt đầu đúng ngày Việt Nam khi init lúc 00:30; hai lệnh init cùng lúc chỉ một lần thành công; test khoá không đoán bằng thời gian; test cấp mã song song đếm số lần chạy để thấy deadlock bị che
- [x] Dọn: cấu hình bảng lấy độ dài tên từ Domain; `updated_at` của bộ đếm theo đồng hồ của app; bỏ `VietnamClock.Today` chưa dùng
- 222 test qua. `npm audit`: 0 lỗ hổng. Chưa quét gói .NET (`dotnet list package --vulnerable`)
- Không sửa, có lý do: kiểm tra tên trống, quá dài để ở Domain vì lệnh `init` không đi qua Api (API sau này không lặp lại); `shop_settings` chỉ một dòng để bước 7; `ShopInitializer` đăng ký cả khi chạy web là vô hại
- Để bước 6: giới hạn độ dài tối đa mật khẩu; ghi nhật ký sai mật khẩu khi chưa đăng nhập (không nới `HttpCurrentUser`); xử lý `SuccessRehashNeeded`; đổi `BusinessRuleException` và lỗi trùng ràng buộc thành ProblemDetails; chuẩn hoá NFC cho tên (bước 8)
- **Chờ người dùng trả lời:** Chuyển khoản khi chưa có tài khoản; sửa ngày bắt đầu và số dư đầu của quỹ Tiền mặt; tên đăng nhập có phân biệt hoa thường

**Bước 4: nền ghi dữ liệu và lệnh `init`**

- [x] 4a: `VietnamClock` (chia ngày lúc 00:00 giờ Việt Nam, giờ lưu UTC), `DiacriticsRemover` (viết thường, bỏ dấu, "đ" thành "d")
- [x] 4b: `IUnitOfWork`: một transaction; lỗi thì không lưu gì; chỉ chạy lại khi deadlock, tối đa 3 lần; gọi lồng nhau bị từ chối. Test tạo deadlock thật, đỏ khi bỏ phần chạy lại
- [x] 4c: `IRowLocks`: khoá mã chống trùng bằng `pg_advisory_xact_lock` (băm SHA-256). Test hai lần gửi cùng mã chỉ ghi một lần, đỏ khi bỏ khoá. Khoá người dùng để bước 6–7
- [x] 4d: `ICodeGenerator`: mã HD000001 từ `counters`, một lần gọi cho cả transaction, khoá theo thứ tự cố định; huỷ thì dãy mã không khuyết. Test 20 transaction song song không trùng mã
- [x] 4e: `IAuditLogger`, `ICurrentUser`: nhật ký trong cùng transaction; app ghi người đăng nhập, lệnh trên máy chủ ghi `ADMIN`
- [x] 4f: lệnh `init` (T2): hỏi tên tiệm, chủ tiệm, mật khẩu gõ không hiện (người dùng chọn), băm bằng `PasswordHasher` của ASP.NET (người dùng chọn); nạp dữ liệu 9.5. Chỉ chạy trên DB trống. Đã thử trên bộ thử: lần đầu nạp đủ, lần hai bị từ chối
- [x] T15 (tài liệu 1.11, người dùng đồng ý): Nhớt, Nước kính nạp với theo dõi kho tắt, bật ở giai đoạn 3
- [x] Từ vựng thêm mã lỗi nghiệp vụ và tên việc ghi nhật ký; tắt log câu SQL của EF Core
- 215 test qua
- Đã thử trong container Linux: init lúc 01:32 ngày 5/12 giờ Việt Nam (18:32 ngày 4/12 UTC) ghi ngày bắt đầu quỹ 5/12; "Nhớt (lít)" thành "nhot (lit)". Chưa thử lệnh `init` qua `dotnet run`

**Bước 3: cơ sở dữ liệu, 21 bảng, `migrate`, tài khoản ít quyền**

- [x] 3a: từ vựng có tên mọi cột của 21 bảng (mục "Cột của từng bảng")
- [x] 3b: `AppDbContext` một cho cả app; tên snake_case tự viết; enum lưu chuỗi CHỮ_HOA kèm CHECK; khoá ngoại không xoá dây chuyền
- [x] 3c: entity phần chung (`counters`, `audit_logs`, người dùng, thiết bị, phiên, cài đặt) và 15 bảng của CarWash, ràng buộc theo 9.3
- [x] 3d: migration `InitialCreate` tạo 21 bảng và 11 bộ đếm mã; tạo migration chỉ qua `scripts/add-migration.ps1`
- [x] 3e: lệnh `migrate` chạy bằng tài khoản chủ rồi cấp quyền cho `app_managers_app`: chỉ đọc ghi dữ liệu, không sửa xoá `audit_logs`, `stock_movements`, không đọc lịch sử migration. Script `deploy/postgres/initdb` tạo tài khoản
- [x] 3f: test tên bảng, cột theo từ vựng; model khớp snapshot; ràng buộc trên PostgreSQL thật; quyền tài khoản app; ranh giới phân hệ
- [x] Đã thử trên bộ thử: `migrate` chạy lại nhiều lần không lỗi, app đăng nhập bằng tài khoản ít quyền, `/api/health` qua Caddy 200

**Bước 3, việc 3g: review (`code-reviewer`, `security-auditor`, `database-reviewer`, `business-rules-reviewer`)**

- Không có lỗi mức Nghiêm trọng, Cao. Đã kiểm tra lại từng điểm với code và tài liệu
- [x] **Bảo mật:** `migrate` dừng, không cấp quyền khi tài khoản app trùng tài khoản chủ, là superuser, có quyền tạo DB, tạo tài khoản, replication, bỏ qua RLS, là thành viên vai trò khác, là `public` hoặc `pg_...`. Test đỏ với code cũ, xanh với code mới
- [x] Script tạo tài khoản: mật khẩu đọc bằng `getenv`, không còn trên dòng lệnh psql; thêm `NOREPLICATION NOBYPASSRLS`. Đã chạy lại trên bộ thử
- [x] Bảng chỉ thêm do cấu hình EF tự đánh dấu, phần chung không ghi cứng tên bảng của CarWash
- [x] Dọn code: một chỗ liệt kê module có bảng (`Program.cs`); tách `CancellationChecks`, `DiscountChecks`; đặt tên chỉ mục một cách; tên enum tiếng Anh trong chú thích
- [x] Test: app vẫn thêm được vào bảng chỉ thêm, khoá dòng được (`FOR UPDATE`, `FOR NO KEY UPDATE`, khoá advisory)
- [x] Migration `AddRuleChecksAndDateIndexes`: chỉ mục theo ngày cho danh sách đơn và sổ quỹ; chỉ hai đầu chuyển quỹ được chung mã; phiếu quỹ tạo tay phải có mã chống trùng; các ràng buộc tài liệu đã nói rõ (thối không quá khách đưa, nợ không quá phải trả, giá vốn không âm, dấu biến động kho, kiểm kho không có tiền, thu nợ chỉ ghi số thực giữ, bỏ đơn vướng phải có lý do...). Đã chạy trên bộ thử
- 165 test qua
- **Chờ người dùng trả lời** trước khi thêm ràng buộc:
  1. Đơn ghi nợ Chờ xác nhận được gửi hộ (N27) không có mã tạm, nhưng 9.3 bắt buộc `ma_tam` ở `don_cho_xu_ly`
  2. Thu dư (4.10.8): khoản thanh toán lưu số đã trừ phần dư, phần dư là phiếu thu khác?
  3. Thu thiếu khi đơn giảm theo %: đổi kiểu giảm sang tiền hay giữ %?
  4. Đơn lưu tạm có giảm cả đơn lớn hơn tổng tiền: cho lưu không? (quyết định CHECK doanh thu thuần của dòng)
  5. Phiếu nhập có dòng số lượng 0; kiểm kho không chênh lệch có ghi biến động 0?
  6. Giảm mặc định lớn hơn đơn giá: đưa giá mới về 0 hay báo lỗi?
  7. Thu quyền xoá (và sửa?) của app ở phiếu quỹ, khoản thanh toán, phiếu thu nợ, phiếu kho, bộ đếm
- Để sau: tên đăng nhập, tên thư mục có phân biệt hoa thường (hỏi khi làm bước 6, 8); `shop_settings` chỉ một dòng (bước 7); số điện thoại chuỗi rỗng (use case); khoá ngoại ghép; chỉ mục trigram khi có màn tìm kiếm

### 04/12/2026 (tiếp)

**Trả lời T3, T14: tài liệu thiết kế 1.10** (người dùng đồng ý sửa 9.3)

- [x] T3: `nhat_ky` thêm `nguon` (NGUOI_DUNG / ADMIN / HE_THONG); `nguoi_dung_id` chỉ bắt buộc khi NGUOI_DUNG. Lệnh admin trên máy chủ ghi rõ là admin, không để dòng không rõ ai làm
- [x] T14: `phieu_thu_no` thêm `cach_tru` (CU_NHAT_TRUOC / MOT_HOA_DON), để gửi lại cùng mã chống trùng so được cách trừ (N31)
- [x] Tăng phiên bản ở `00-MUC-LUC.md`, ghi lý do; từ vựng thêm `actor_type`, `allocation_mode` và giá trị enum; cập nhật [thiết kế source base](2026-12-04-thiet-ke-source-base.md)
- Chưa sửa trang chủ tiệm duyệt: hai thay đổi là kỹ thuật, chủ tiệm không cần duyệt

**Bước 2, việc 2e: review (`code-reviewer`, `security-auditor`)**

- `code-reviewer` 9 điểm, `security-auditor` 10 điểm và 2 nghi ngờ. Đã kiểm tra lại từng điểm; các lỗi thật đều viết test tái hiện trước khi sửa
- [x] **Lỗi thật, mức cao:** để trống `ReverseProxy:TrustedProxies` (mặc định) thì app tin `X-Forwarded-*` của mọi máy, vì ASP.NET Core bỏ kiểm tra khi hai danh sách cùng rỗng. Lần thử bằng tay không thấy vì lúc đó đã đặt địa chỉ Caddy. Sửa: danh sách trống thì không đọc header nào. 3 test mới đặt địa chỉ người gửi cho máy chủ test; test trường hợp trống đỏ trước khi sửa
- [x] Địa chỉ Caddy phải viết đầy đủ: `IPAddress.TryParse` nhận "172.30.10" thành 172.30.0.10. Bỏ test luôn qua (`Assert.NotNull(client)`)
- [x] **Lỗi 500 mất header bảo mật** (cả hai agent): bộ bắt lỗi xoá header đã đặt. Sửa: đặt header lúc bắt đầu gửi phản hồi. Thêm test 500 đầu tiên (còn thiếu từ bước 1): ProblemDetails `INTERNAL_ERROR`, không lộ nội dung lỗi, có header bảo mật. Test đỏ trước khi sửa
- [x] API trả `Cache-Control: no-store`: điện thoại không giữ giá vốn, báo cáo, quỹ trong bộ nhớ đệm (16.2)
- [x] **Container test mở ra mạng ngoài** (nghi ngờ A, đã xác minh): PostgreSQL test (mật khẩu `postgres`) và Ryuk mở trên `0.0.0.0`. Ryuk có quyền điều khiển Docker và xoá theo nhãn cho bất kỳ ai kết nối, nên máy trong Wi-Fi tiệm có thể xoá bộ thật trong lúc chạy test. Sửa: tắt Ryuk, chỉ mở `127.0.0.1`, mật khẩu ngẫu nhiên. Đã thử: cổng là `127.0.0.1:…`, không còn Ryuk, container được xoá khi xong
- [x] Cấu hình: địa chỉ Caddy một chỗ (YAML anchor); `.env.example` để trống mật khẩu, chép nguyên thì Compose dừng (đã thử); `npm ci --ignore-scripts` (đã build lại image); `.dockerignore` thêm file nén, `.pgpass`, khoá SSH, `wwwroot`; ghi chú chứng chỉ gốc bộ thử không cài lên điện thoại bán hàng
- [x] Code test: tên file giả lấy từ hằng; đọc danh sách project một lần; chuyển test proxy sang thư mục `ReverseProxy/`
- [x] Đã chạy thêm: không có gói NuGet, npm có lỗ hổng; chữ ký npm hợp lệ; lịch sử Git không có file bí mật (chỉ `.env.example`)
- 76 test qua; bộ thử chạy lại qua Caddy đạt
- Để cho bước sau (ghi ở "Việc tiếp theo"): CSP, `Permissions-Policy`, `Cross-Origin-Opener-Policy` (bước 5, thử với bản build Vite); `Clear-Site-Data` khi đăng xuất, cookie `Secure` luôn bật, nơi lưu khoá Data Protection (bước 6); role PostgreSQL riêng cho app, không dùng siêu quản trị (bước 3); bộ thật: `AllowedHosts` không được là `*`, tách mạng caddy/app và app/db, `no-new-privileges`, `cap_drop`, HSTS, chứng chỉ gốc có `nameConstraints` theo 16.3; tường lửa Windows không mở 8443 cho Wi-Fi khách
- Không sửa: hai luật ArchUnit hiện đúng hiển nhiên vì `Application`, `Domain`, `Infrastructure` chưa có kiểu; đã thử bằng lớp tạm cho luật mới, thử lại khi có kiểu thật (bước 3–4). `POST` tới đường dẫn trang trả `index.html` 200: vô hại, không phải API

**Bước 2, việc 2d: Compose bộ thử, Caddy, header bảo mật**

- [x] `compose.yml` bộ thử `app-managers-dev`: `postgres:17` (DB `app_managers_dev`, chỉ mở `127.0.0.1:54321`), `app` (không mở cổng), `caddy:2` (https 8443). Mật khẩu và `LAN_IP` trong `.env`; thiếu thì Compose dừng và báo. Có `.env.example`
- [x] `deploy/Caddyfile.dev`: chứng chỉ Caddy tự cấp (`tls internal`) cho `localhost` và `LAN_IP`; `default_sni` để mở bằng IP; tắt HTTP/3 vì chỉ mở cổng TCP; bỏ header `Server`
- [x] `Host/ReverseProxy/`: chỉ tin `X-Forwarded-For`, `X-Forwarded-Proto` từ địa chỉ Caddy (172.30.10.2, cấu hình `ReverseProxy:TrustedProxies`); bỏ mặc định tin localhost. Địa chỉ sai thì app không khởi động (`ValidateOnStart`). Mạng Compose có dải cố định; container khác chỉ nhận địa chỉ từ .128 để không lấy mất địa chỉ của Caddy (lần chạy đầu bị lỗi đúng vì vậy)
- [x] `AllowedHosts` trong Compose: `localhost;LAN_IP`
- [x] `Host/Security/`: `X-Content-Type-Options`, `X-Frame-Options: DENY`, `Referrer-Policy: same-origin` đặt ở app (giống nhau ở tiệm và VPS, test được); Kestrel không gửi `Server`. HSTS để cho Caddy bộ thật. Điểm còn lại từ review bảo mật bước 1
- [x] 5 test mới: header bảo mật ở trang, API, lỗi API; địa chỉ Caddy sai thì app không khởi động. 70 test qua
- [x] **Đã thử qua Caddy**, kiểm tra chứng chỉ thật (không bỏ qua kiểm tra): `https://localhost:8443` ra trang React, `/orders` ra trang, `/api/health` 200, `/api/nope` 404 JSON, `POST /api/health` 405 JSON. `https://192.168.1.8:8443` qua được bằng curl trong container Linux (HTTP/2); chứng chỉ có `IP Address:192.168.1.8`
- [x] **App sau Caddy nhận đúng địa chỉ gốc** (endpoint tạm, đã xoá): qua Caddy thấy `https` và `localhost:8443`; `X-Forwarded-For` giả từ trình duyệt bị Caddy bỏ; gửi thẳng vào app từ container khác với header giả thì app vẫn thấy `http` và địa chỉ thật. `Host` lạ gửi thẳng vào app ra 400
- `.gitignore`, `.dockerignore` chặn thêm `*.crt`, `*.cer` (chứng chỉ gốc lấy ra để cài điện thoại)
- Giới hạn: Docker Desktop trên Windows chuyển cổng qua cổng mạng ảo, nên app thấy địa chỉ người gửi là `172.30.10.128`, không phải IP điện thoại. Chỉ ảnh hưởng log; khoá đăng nhập theo tên đăng nhập nên không bị ảnh hưởng
- Giới hạn: curl của Windows (schannel) không khớp chứng chỉ theo IP; trình duyệt và curl Linux thì được. Chưa thử trên điện thoại thật (bước 10)
- Chứng chỉ Caddy tự cấp hạn 12 giờ, Caddy tự gia hạn; chứng chỉ gốc hạn 10 năm, nằm trong volume `caddy-data`. Bộ thật dùng cách ở mục 16.3 (chứng chỉ cho đúng IP, như mkcert), chọn ở bước 6 hoặc trước ngày bán
- Bộ thật cần: `AllowedHosts` đúng địa chỉ (mặc định `*` ở `appsettings.json`), HSTS ở Caddy, `compose.prod.yml`

**Bước 2: bản build của `Host` có đủ DLL**

- [x] Người dùng chọn: `Host` tham chiếu thêm `CarWash.Application`, `CarWash.Domain` chỉ để chép DLL. Sửa `AllowedReferences`, sơ đồ và mục 1 [thiết kế source base](2026-12-04-thiet-ke-source-base.md)
- [x] Test mới `HostReferencesEveryRuntimeProject`: `Host` phải khai mọi project trong `src` (trừ analyzer), để module mới không bị quên. Test mới `HostDoesNotUseCarWashApplicationOrDomain` (ArchUnit). Đã thử: bỏ tham chiếu `Domain` thì test đỏ; lớp tạm trong `Host` gọi use case tạm thì test đỏ đúng lớp
- [x] `IntegrationTests` bật lại tham chiếu bắc cầu: bản build của test trước đó chỉ có `AppManagers.Host.dll`, sẽ lỗi khi `Program.cs` gọi vào module
- [x] Build lại image: `/app` có đủ 7 DLL. 65 test qua

**Bước 2, việc 2c: Dockerfile**

- [x] `Dockerfile` 3 tầng: build React bằng `node:22-alpine`, build backend bằng `dotnet/sdk:10.0` (restore ở chế độ khoá), chạy bằng `dotnet/aspnet:10.0` (Ubuntu 24.04). React chép vào `wwwroot`. Chạy bằng người dùng `app` (không phải root), cổng 8080
- [x] Build image mất khoảng 25 giây (có bộ nhớ đệm gói). Đã chạy thử: `/`, `/orders` ra trang React; `/api/health` 200; `/api/nope` 404 JSON; `POST /api/health` 405 JSON; môi trường `Production`
- [x] **Thử trong container** bằng chương trình tạm (không đưa vào repo): múi giờ `Asia/Ho_Chi_Minh` đúng, 16:59 UTC là 23:59, 17:00 UTC là 00:00 ngày hôm sau; ICU bật (không ở chế độ invariant); bỏ dấu ra `rua xe duong ho chi minh aaaaa` (chữ "đ" phải đổi riêng, như 16.2 đã dặn); so sánh bỏ qua dấu coi "đường" bằng "duong"
- Thẻ image chỉ ghim bản chính (`10.0`, `22`) để build lại là có bản vá bảo mật
- **Phát hiện:** bản publish thiếu `CarWash.Application.dll`, `CarWash.Domain.dll`, vì `Host` không tham chiếu trực tiếp và tham chiếu bắc cầu đã tắt. Hiện chưa có code gọi tới nên app vẫn chạy; endpoint đầu tiên dùng use case sẽ lỗi `FileNotFoundException`. Đã sửa ở mục dưới

**Bước 2: file khoá gói NuGet**

- [x] `RestorePackagesWithLockFile` trong `Directory.Build.props`: mỗi project có `packages.lock.json` ghi bản và mã băm mọi gói. Điểm còn lại từ review bảo mật bước 1
- [x] Đã thử: `dotnet restore --locked-mode` qua; đổi bản `Npgsql` mà không cập nhật file khoá thì báo NU1004
- [x] Gặp lỗi restore không rõ nguyên nhân ("RestoreTask returned false"): do chú thích XML có hai dấu gạch nối liền nhau. Đã sửa chú thích

**Bước 2, việc 2b: PostgreSQL thật trong test (Testcontainers)**

- [x] Gói `Testcontainers.PostgreSql` 4.17.0 (MIT, ra 16/11/2026) và `Npgsql` 10.0.4 (giấy phép PostgreSQL). Gói kèm theo (Docker.DotNet.Enhanced, SSH.NET, SharpZipLib, BouncyCastle) đều MIT; không có lỗ hổng
- [x] `PostgreSqlFixture`: một container `postgres:17` cho cả lần chạy test, tự xoá khi xong. Không đọc chuỗi kết nối của máy
- [x] Test đầu: container chạy PostgreSQL 17. Đã xác minh Testcontainers chạy được trên máy này (mục 9 thiết kế source base ghi "chưa xác minh"); cả bộ test mất khoảng 20 giây
- [x] Sửa lỗi gặp khi thử: xoá `Host/wwwroot` thì app và test không khởi động (`DirectoryNotFoundException`), vì SDK ghi lại thư mục này lúc build cho tính năng "static web assets" của Blazor. Tắt tính năng đó ở `Host`. Đã thử: build khi có `wwwroot`, xoá đi, test và `dotnet run` vẫn chạy; test vẫn dùng `wwwroot` giả, không dùng thư mục thật

**Bước 2, việc 2a: `Host` phục vụ React, project `IntegrationTests`**

- [x] Bật Docker Desktop. Máy có container, volume của dự án khác (pgadmin, cenvo...): không đụng tới. Cổng 8443, 54321 còn trống
- [x] `Host/Frontend/`: phục vụ file React trong `wwwroot`; mọi đường dẫn trang trả `index.html`. `index.html` gửi `Cache-Control: no-cache` để điện thoại nhận bản mới; file trong `/assets` (có mã băm) lưu đệm 1 năm
- [x] Đường dẫn `/api/...` không có thì vẫn 404 JSON `NOT_FOUND`, không ra trang React; `/API/...` viết hoa cũng vậy; `/api-docs` vẫn là trang React. File không có (`/assets/missing.js`) ra 404
- [x] Thử cách đầu (endpoint dự phòng riêng cho `/api`) thì test bắt được lỗi: `POST /api/health` ra 404 thay vì 405. Đổi sang ràng buộc đường dẫn `notApi` cho trang React
- [x] Project `AppManagers.IntegrationTests`, gói `Microsoft.AspNetCore.Mvc.Testing` 10.0.15 (MIT). `AppFactory` chạy app với `wwwroot` giả. 12 test: `/api/health`, 404, 405, trang React, lưu đệm
- [x] Đã chạy thử với React build thật chép vào `wwwroot`: `/`, `/orders` ra trang, file JS có lưu đệm, `/api/nope` 404 JSON, `POST /api/health` 405 JSON
- Chưa có test 400 (JSON hỏng) và 500: cần endpoint nhận JSON; thêm khi có endpoint thật (bước 6)


### 04/12/2026

**Đổi quy tắc commit sang tiếng Anh và gitmoji**

- [x] Viết lại nội dung 16 commit đã có sang tiếng Anh, thêm gitmoji. Code không đổi; bản cũ giữ ở nhánh `backup/vietnamese-messages`
- [x] `.claude/CLAUDE.md`: commit sau viết tiếng Anh, dòng đầu bắt đầu bằng gitmoji; có danh sách gitmoji theo loại việc

**Review bước 1: frontend (`code-reviewer`, điểm 9, 10) và tổng kết**

- [x] `tsconfig.node.json` bật `noUncheckedIndexedAccess` như `tsconfig.app.json`
- [x] Proxy Vite đổi khoá thành `/api/`, để `/apix` không bị chuyển sang backend. Đã chạy thử cả hai
- Tổng kết review bước 1: `code-reviewer` 10 điểm, sửa cả 10 (điểm 1 làm thêm AM0002 vì BannedApiAnalyzers không bắt được phép ép kiểu). `security-auditor` 6 điểm: sửa 3 (`.dockerignore`, `.gitignore`, nguồn NuGet), 2 điểm để cho bước 2 và 6, 1 điểm người dùng tự quyết (tắt gửi số liệu dùng); bỏ qua nghi ngờ về một gói npm vì đã xác minh

**Review bước 1: test kiến trúc chặt hơn (`code-reviewer`, điểm 3, 7)**

- [x] Luật `Host` bỏ `WithoutRequiringPositiveResults`: `Host` đã có lớp ngoài `Program`, nên bộ lọc chọn sai sẽ làm test đỏ thay vì xanh mà không kiểm tra gì
- [x] Thêm test: không `.csproj` nào trong `backend/src` tự khai `DisableTransitiveProjectReferences`. Đã thử: thêm dòng đó vào `CarWash.Api.csproj` thì test đỏ đúng project

**Review bước 1: luật đặt tên chạy khi build (`code-reviewer`, điểm 2)**

- [x] Đã thử: trường private sai tên vẫn build qua. Luật ngoặc nhọn và namespace một dòng thì có chạy. Nguyên nhân: luật đặt tên cần khai mức của IDE1006
- [x] `.editorconfig`: thêm `dotnet_diagnostic.IDE1006.severity`; `const` và `static readonly` đặt PascalCase; các trường private khác `_camelCase`. Đã thử: chỉ 2 trường sai tên bị báo, code hiện có không phải sửa

**Review bước 1: chặn làm tròn ngầm (`code-reviewer`, điểm 1, 4, 5, 6, 8)**

- [x] Đã thử, đúng như agent báo: `Convert.ToInt64(decimal)`, `decimal.ToInt64`, `decimal.Truncate`, `Math.Floor/Ceiling(decimal)` và phép ép `(long)amount` đều build qua. Mỗi cách đều làm tròn khác AwayFromZero, đi vòng qua `MoneyRounding`
- [x] `BannedSymbols.txt` cấm thêm các hàm trên (bản `decimal`) cho `long` và `int`
- [x] Phép ép `(long)decimal` không bắt được bằng BannedApiAnalyzers (đã thử `op_Explicit`, không có tác dụng). Thêm analyzer **AM0002** `NoDecimalToIntegerCastAnalyzer`: báo khi ép `decimal` hoặc `decimal?` sang số nguyên. 8 test; đã thử trong build thật
- [x] AM0001: bắt thêm `Half`, `NFloat`; sửa chú thích cho đúng việc bỏ báo trùng; thêm test báo đúng một lần cho `(long)(price * 1.5)`, test bắt `[Range(0.5, 99.5)]`, test không báo nhầm `TimeSpan.FromDays(30)`, `decimal * int`
- [x] Tách phần biên dịch đoạn mẫu của test analyzer ra `AnalyzerTestRunner`, dùng chung cho hai lớp test
- `MoneyRounding` (khi có) sẽ tắt cả RS0030 và AM0002 ở đúng file đó

**Review bước 1: bảo mật (`security-auditor`)**

- [x] Không có lỗi nghiêm trọng; lỗi trả ra không lộ chi tiết. `npm audit`, `dotnet list package --vulnerable` không có lỗ hổng; chữ ký 237 gói npm hợp lệ; lịch sử commit không có bí mật
- [x] Sửa `.dockerignore`: Docker chỉ áp mẫu ở thư mục gốc, nên thêm `**/` cho mọi mẫu bí mật, sao lưu; thêm `appsettings.Local.json`, phiên Playwright, `.sql`, `.log`. Giữ `*.md` chỉ ở gốc vì `AnalyzerReleases*.md` cần lúc build. Chưa thử được vì chưa có Docker (bước 2)
- [x] Sửa `.gitignore`: `secrets/`, `backups/` chặn ở mọi cấp; thêm `*.sql`, `*.tar`, `*.zst`, `*.7z`, `.pgpass`, khoá SSH. Đã thử bằng `git check-ignore`
- [x] Thêm `nuget.config`: chỉ tải gói từ nuget.org, bỏ nguồn ở cấp máy. Restore và build qua
- Không sửa, để cho bước sau: `AllowedHosts` theo tên miền thật và kiểm tra `Origin` theo danh sách cấu hình, không so với `Request.Host` (bước 2, 6); địa chỉ Vite chỉ được chấp nhận trong `appsettings.Development.json`, thử điện thoại qua Caddy chứ không dùng `vite --host` (bước 6); file khoá NuGet và `--locked-mode` khi build image (bước 2); không bật `EnableSensitiveDataLogging` hay chi tiết lỗi của Npgsql ở bản thật (bước 3); header bảo mật ở Caddy hay app (bước 2)
- Người dùng tự quyết: tắt gửi số liệu dùng của bộ chạy test bằng biến `TESTINGPLATFORM_TELEMETRY_OPTOUT=1`, `DOTNET_CLI_TELEMETRY_OPTOUT=1`
- Bỏ qua: nghi ngờ gói `napi-windows-process-start-time`. Đây là gói tuỳ chọn của chính Vite, người đăng thuộc nhóm Vite, giấy phép MIT, chữ ký hợp lệ

**Bước 1, việc 1f: React trống với Vite**

- [x] `frontend/` tạo từ mẫu `react-ts` của create-vite 9.4: React 19.3, Vite 8.4. Bỏ hình, logo, trang đếm của mẫu; trang chỉ có tên app, `lang="vi"`
- [x] Vite chuyển `/api` sang `http://localhost:5054`. Đã chạy thử backend cùng Vite: `/api/health` qua cổng 5173 ra `Healthy`, đường dẫn sai ra 404 JSON
- [x] ESLint 10 với `typescript-eslint` bộ `strictTypeChecked`, React Hooks, React Refresh; Prettier 3 (không chấm phẩy, nháy đơn, 100 ký tự); Vitest 5 với jsdom và Testing Library; TypeScript bật `strict`, `noUncheckedIndexedAccess`
- [x] Đã thử viết sai: ESLint báo đủ `any`, Promise bị bỏ quên, trả `any`
- [x] Một test: trang hiện tên app. Build, lint, kiểm tra định dạng, test đều qua; đã chạy đúng các lệnh ghi ở `.claude/CLAUDE.md`
- [x] Mọi gói đều giấy phép MIT. Ghi `engines.node >= 22.14.0`
- Khác mẫu: mẫu mới của Vite dùng oxlint và TypeScript 7. Đã đổi sang ESLint theo thiết kế (sau này cần luật chặn import sai chiều), và TypeScript **6.0** vì `typescript-eslint` chỉ hỗ trợ TypeScript dưới 6.1
- Khác: jsdom 30 trở lên đòi Node 22.22.2; máy có Node 22.14 nên dùng jsdom 29. Nâng Node thì nâng được jsdom
- Lần chạy test đầu tiên sau khi cài gói báo lỗi "no tests"; không tái hiện được qua 6 lần chạy sau, kể cả khi xoá bộ nhớ đệm. Gặp lại thì ghi lại toàn bộ thông báo
- Chưa làm: `Host` phục vụ file React đã build (cùng Dockerfile ở bước 2); luật ESLint chặn import sai chiều (khi có thư mục feature)

**Bước 1, việc 1e: `/api/health`, ProblemDetails và hai phép thử**

- [x] `GET /api/health` trả `Healthy` (chỉ nhận GET)
- [x] `Host/Errors/ApiProblemDetails`: mọi lỗi trả ProblemDetails có `code`. Mã chung thêm vào từ vựng trước: `VALIDATION_FAILED`, `BAD_REQUEST`, `NOT_FOUND`, `METHOD_NOT_ALLOWED`, `INTERNAL_ERROR`, `HTTP_ERROR`. Lỗi nghiệp vụ đã có `code` riêng thì giữ nguyên
- [x] Đã chạy thử bằng `curl`: đường dẫn `/api` không có → 404 `NOT_FOUND`; sai phương thức → 405; JSON hỏng → 400 `BAD_REQUEST`; lỗi máy chủ → 500 `INTERNAL_ERROR`, không lộ nội dung lỗi
- [x] Sửa: lúc lập trình, JSON hỏng ra 500 vì Minimal API ném lỗi; nay giữ 400 như lúc chạy thật
- [x] **Thử `AddValidation()`** (mục 4.6 thiết kế): gọi ở `Host` thì **không** kiểm tra kiểu request ở `CarWash.Api`, dữ liệu sai vẫn 200. Gọi thêm trong `CarWash.Api` thì đúng: 400, có `errors` theo trường và `code: VALIDATION_FAILED`. Không cần `[ValidatableType]`. Lý do: bộ sinh code chỉ thấy endpoint trong project gọi `AddValidation()`
- [x] **Thử trạng thái dạng chuỗi** (mục 1 thiết kế): `Api` dùng được `"DRAFT"` qua hằng ở `Application` mà không tham chiếu `Domain`. Nhưng build **vẫn qua** khi `Application` trả kiểu có enum của `Domain`, JSON ra `0`. Đã thêm test kiến trúc: thuộc tính công khai của `CarWash.Application` không được dùng kiểu của `Domain`, kể cả trong `List<...>`, `?`, mảng. Đã thử, test đỏ đúng 2 thuộc tính sai
- Khi làm endpoint đầu tiên của CarWash: `CarWash.Api` thêm `FrameworkReference` `Microsoft.AspNetCore.App`; `AddCarWashModule()` phải gọi `AddValidation()`; `Host` gọi `AddValidation()` cho endpoint của mình
- Cần xem lại ở bước 5–6: tên trường trong `errors` ra `Name` (chữ hoa đầu), không khớp JSON `name`; câu lỗi tiếng Anh, React phải dùng `code` để hiện tiếng Việt
- Chưa làm: test HTTP tự động cho 404, 405, 400, 500 (cần `IntegrationTests`, bước 2); đổi `BusinessRuleException` thành ProblemDetails (khi có lớp này, bước 4); code tạm của hai phép thử đã xoá

**Bước 1, việc 1d: test kiến trúc**

- [x] Gói `TngTech.ArchUnitNET` 0.13.5 (Apache-2.0, các gói kèm theo đều MIT, bản mới nhất ra 26/10/2026), chỉ ở `UnitTests`. Dùng gói lõi, không dùng gói nối xUnit để không bị ràng phiên bản xUnit
- [x] `ArchitectureRulesTests`: lớp nào trong `Host` ngoài `Program` dùng kiểu của hai project `Infrastructure` thì test đỏ; `CarWash.Domain` dùng kiểu của `Shared` ngoài namespace `AppManagers.Shared.Common` thì test đỏ. Đọc cả thân hàm, không chỉ khai báo
- [x] `UnitTests` tham chiếu thêm `Host`, `Shared`, hai project `Infrastructure`, `CarWash.Domain` để đọc mã đã build
- [x] Đã thử làm sai bằng lớp tạm rồi xoá: `Host` dùng `CarWash.Infrastructure` ngoài `Program.cs` thì đỏ đúng lớp, trong `Program.cs` thì không; `Domain` dùng `Shared.Abstractions` và `Shared.CommonExtra` thì đỏ, dùng `Shared.Common` thì không
- [x] Thông báo lỗi in đủ từng vi phạm, mỗi dòng một lớp
- Hiện các project chưa có lớp nào, nên hai luật đúng hiển nhiên (đã cho phép, không báo lỗi)
- Chưa làm: cho lệnh `migrate` dùng `Infrastructure` (thêm khi tạo lệnh, bước 3); luật `Auth/Domain`, `Settings/Domain` không dùng `Application`, `Abstractions` (thêm khi có các thư mục đó)

**Sửa lỗi: CA1716 chặn mọi lớp trong `AppManagers.Shared`**

- [x] Khi thử test kiến trúc (1d) mới thấy: CA1716 báo namespace `AppManagers.Shared.*` vì `Shared` là từ khoá của Visual Basic. Cảnh báo là lỗi, nên thêm lớp nào vào `Shared` cũng hỏng build
- [x] `.editorconfig`: CA1716 bỏ qua tên namespace, vẫn kiểm tra tên lớp, hàm, thuộc tính, sự kiện, tham số. Lý do: chỉ dùng C#, tên project là `[YC]`
- [x] Đã thử: lớp trong `AppManagers.Shared.Common` build qua

**Bước 1, việc 1c: analyzer cấm `double`, `float` và hàm làm tròn**

- [x] Gói `Microsoft.CodeAnalysis.BannedApiAnalyzers` 5.6.0 (MIT) gắn vào mọi project. `backend/BannedSymbols.txt` cấm `Math.Round`, `decimal.Round` (mọi bản cho `decimal` và `double`) và kiểu `double`, `float`. Lỗi RS0030
- [x] Đã thử: BannedApiAnalyzers **không** báo lỗi khi khai báo trường, thuộc tính, tham số, biến kiểu `double`, khi viết `1.5` hay ép kiểu `(double)`; chỉ báo khi gọi hàm của kiểu đó. Đây là điểm mục 4.1 thiết kế source base dặn thử
- [x] Người dùng chọn viết analyzer riêng: project `AppManagers.Analyzers` (netstandard2.0, gói `Microsoft.CodeAnalysis.CSharp` 4.14.0, MIT), lỗi AM0001. Báo mọi chỗ viết tên kiểu `double`, `float` (kể cả `var`, `double?`, `List<float>`) và mọi biểu thức có giá trị `double`, `float` (như `price * 1.5`, `TimeSpan.TotalMinutes`). Bỏ qua code sinh tự động
- [x] Gắn vào mọi project qua `Directory.Build.props`. Chọn Roslyn 4.14.0 vì analyzer không được mới hơn trình biên dịch (SDK 10.0.404 có Roslyn 5.9)
- [x] 15 test cho AM0001: 11 cách dùng bị báo, 3 cách dùng `long`, `decimal` không bị báo, code sinh tự động không bị báo. Thêm `AppManagers.Analyzers` vào `ProjectReferenceTests`
- [x] Đã thử viết sai trong `CarWash.Domain`: build báo đủ RS0030 và AM0001 ở từng dòng sai
- Khác thiết kế: mục 4.1 chỉ có `BannedSymbols.txt`; nay thêm project analyzer và gói `Microsoft.CodeAnalysis.CSharp` (mục 9 thiết kế chưa có gói này)
- Chưa làm: `MoneyRounding` (làm khi có công thức tiền); nó sẽ là file duy nhất tắt RS0030

**Bước 1, việc 1b: solution và project**

- [x] `AppManagers.slnx` ở gốc repo; 7 project ở `backend/src` theo mục 1 thiết kế source base; `backend/tests/AppManagers.UnitTests`
- [x] `Directory.Build.props`: net10.0, cảnh báo là lỗi, phân tích mức `latest-recommended`, kiểm tra định dạng khi build, tắt tham chiếu bắc cầu, không bật `InvariantGlobalization`
- [x] `Directory.Packages.props`: phiên bản gói ở một chỗ. Chỉ có `xunit.v3` 4.0.3 (Apache-2.0)
- [x] Test `ProjectReferenceTests`: mỗi project tham chiếu **đúng** danh sách cho phép; mọi project đều có trong danh sách; tham chiếu bắc cầu vẫn tắt
- [x] Đã thử làm sai: `Api` dùng kiểu của `Domain` qua bắc cầu thì build lỗi CS0234 (bật lại bắc cầu thì build qua, nên đúng là dòng cấu hình chặn); thêm `Api → Domain` vào `.csproj` thì test đỏ đúng project; bật lại bắc cầu thì test đỏ
- [x] Ghi cấu trúc và lệnh build, test, chạy backend vào `.claude/CLAUDE.md`; đã chạy thử từng lệnh
- Khác thiết kế: xUnit v3 bản 4 không chạy qua VSTest trên SDK 10. Đã chọn Microsoft.Testing.Platform trong `global.json`, bỏ `Microsoft.NET.Test.Sdk` và `xunit.runner.visualstudio`. Lệnh test là `dotnet test --solution AppManagers.slnx`. Mục 9 thiết kế source base ghi "chưa xác minh `dotnet test` với xUnit v3": nay đã xác minh
- Chưa làm: `Host` chỉ chạm `Infrastructure` ở `Program.cs`, `Domain` chỉ dùng `Shared.Common` (việc 1d, cần ArchUnitNET)

**Bước 1, việc 1a: tệp cấu hình repo**

- [x] Đổi nhánh `master` thành `main` (người dùng chọn)
- [x] `.gitattributes`: mọi file chữ dùng LF, vì app chạy trong container Linux; `.bat`, `.cmd` dùng CRLF
- [x] `.editorconfig`: UTF-8, LF; C# thụt 4, namespace một dòng, luôn có ngoặc nhọn, trường private `_camelCase`
- [x] `global.json` ghim SDK 10.0.404, cho dùng bản 10.0 mới hơn
- [x] `.gitignore` thêm theo mục 1 thiết kế source base: `wwwroot/` của `Host`, `playwright/.auth/`, `*.sql.gz`, `compose.override.yaml`, `docker-compose.override.yaml`
- [x] `.dockerignore` chặn `.env*`, khoá, bản sao lưu, `.git`, `node_modules`, `bin`, `obj`, tài liệu, ảnh và video
- Đã kiểm tra: `dotnet --version` trong repo ra 10.0.404; `git check-ignore` chặn đúng; mọi file trong Git là LF

**Commit đầu tiên**

- [x] Thêm `image-thamchieu/`, `video-mota/` vào `.gitignore`: người dùng chọn không đưa ảnh và video vào Git
- [x] Commit tài liệu thiết kế, `work/`, `.claude/` (trừ `settings.local.json`)
- Kế hoạch bước 1: 1a tệp cấu hình repo, 1b solution và 7 project, 1c analyzer cấm `double` và `Math.Round`, 1d test kiến trúc, 1e `/api/health` và ProblemDetails, 1f React với Vite. Mỗi việc một commit

**Quy định commit**

- [x] Sửa phần Git trong `.claude/CLAUDE.md`: commit ngay khi xong mỗi việc; không ghi thông tin về Claude trong commit; push chỉ khi được yêu cầu
- [x] Thêm "đã commit" vào điều kiện xong

**Rà soát cuối và chốt thiết kế source base**

- [x] `system-architect` rà đề xuất với tài liệu 1.9: 6 điểm ở mẫu thiết kế, 6 mâu thuẫn, 9 điểm còn thiếu. Đã kiểm tra lại với tài liệu; không theo 1 điểm (phần nghìn vẫn đủ cho phần trăm 2 số lẻ)
- [x] Người dùng chốt: analyzer thay kiểu bọc `Money`; bỏ `FundLedger`, dùng factory theo loại; chỉ giữ cột `business_line`, chưa có bộ lọc; K1b, K3–K7, K9, K12 như đề xuất
- [x] Viết [thiết kế source base](2026-12-04-thiet-ke-source-base.md) bản chốt; đề xuất cũ giữ làm lịch sử
- [x] Sửa `.claude/CLAUDE.md` trỏ tới bản chốt; sửa từ vựng
- Chưa làm: T3, T14 (đổi 9.3, cần đồng ý trước bước 3)

**Thêm mẫu thiết kế vào đề xuất cấu trúc**

- [x] Thêm mục 1.4 vào [đề xuất cấu trúc](2026-12-03-de-xuat-cau-truc-solution.md): gọi tên 12 mẫu đã có; thêm 8 mẫu ở backend và 4 mẫu ở React
- [x] Thêm vào mục 9 (đã loại): id có kiểu riêng, transaction tự động, mẫu State nhiều lớp
- [x] Thêm từ mới vào `.claude/glossary.md`; thêm K12 vào "Cần chốt"
- Chưa làm: chốt K12

**Tài liệu 1.9: thêm 4 quy tắc khi gửi nhiều lần hoặc làm cùng lúc**

- [x] N31: gửi lại phiếu cùng mã nhưng khác nội dung thì từ chối (16.2, NT19, trường hợp 42)
- [x] N32: Lưu tạm khác nội dung là một lần sửa, xét theo phiên bản (4.3)
- [x] N33: hai máy cùng huỷ một phiếu chỉ huỷ một lần (16.2, trường hợp 43)
- [x] N34: hai chủ tiệm khoá nhau cùng lúc vẫn còn một chủ tiệm (2.1, trường hợp 44)
- [x] Mỗi chỗ thêm ghi ngày và lý do; bảng tổng hợp ở `00-MUC-LUC.md`
- Chưa thêm: T3 và cách lưu "tự chia" của phiếu thu nợ, vì chưa có câu trả lời

**Rà soát thiết kế sau khi đổi sang AppManagers**

- [x] Đối chiếu đề xuất cấu trúc với tài liệu 1.8: [16 điểm](2026-12-04-ra-soat-thiet-ke-app-managers.md), 3 điểm mức cao
- [x] Người dùng đồng ý; đã sửa cả 16 điểm vào đề xuất và từ vựng: chống trùng theo từng việc, thứ tự khoá 8 bậc, chặn tham chiếu bắc cầu, script migration, `LogoutGuard`, màn nhật ký ở bước 7

**Đổi tên dự án thành `app-managers`, CarWash thành module**

- [x] Người dùng chốt: solution `AppManagers`, `CarWash` là module trọn gói có bộ project riêng
- [x] Sửa [đề xuất cấu trúc](2026-12-03-de-xuat-cau-truc-solution.md), `.claude/CLAUDE.md`, `.claude/glossary.md`. API rửa xe thêm tiền tố `/api/car-wash`
- [x] Thêm project `AppManagers.Infrastructure` để `CarWash.Domain` không phụ thuộc EF Core; chờ chốt ở K1b
- Chưa làm: đổi tên thư mục `car-washing` trên máy. [Rà soát source base](2026-12-03-ra-soat-source-base.md) giữ tên cũ vì là bản ghi lịch sử

**Sửa thiết kế source base theo rà soát**

- [x] Sửa đề xuất cấu trúc: module, transaction, khoá, chống trùng, API, frontend, các bước giai đoạn 1
- [x] Tạo `.claude/glossary.md`: từ vựng, module sở hữu 21 bảng, giá trị enum
- [x] Sửa `.claude/CLAUDE.md`: hết mâu thuẫn về tên bảng, enum và việc sửa tài liệu; gộp ý trùng
- Chưa làm: cài skill `wondelai/skills@clean-architecture` (chờ người dùng đồng ý)

### 03/12/2026

**Đề xuất cấu trúc solution**

- [x] `system-architect` đề xuất, đã đối chiếu với tài liệu: [đề xuất cấu trúc](2026-12-03-de-xuat-cau-truc-solution.md). Chờ chốt, chưa tạo project
- [x] Sửa đề xuất theo yêu cầu mở rộng thêm module (mục 1.1 của đề xuất)
- [x] Thêm cách mở rộng sang cà phê, kho và bán vật tư, đồ gia dụng (mục 1.2 của đề xuất); chỉ chuẩn bị cấu trúc
- [x] `system-architect` rà lại thiết kế source base: [kết quả](2026-12-03-ra-soat-source-base.md). Chưa sửa thiết kế
- [x] Thêm mục "Clean code" vào `.claude/CLAUDE.md`: ưu tiên code dễ đọc nhất
- [x] Người dùng chốt Clean Architecture; viết lại mục 1, 1.1, 2 và thêm mục 1.3 về dịch vụ ngoài. Đã ghi vào `.claude/CLAUDE.md`
- [x] Người dùng chốt: code, thư mục đặt tên tiếng Anh; tiếng Việt để giải thích. Đã ghi vào `.claude/CLAUDE.md`, đổi tên trong đề xuất và thêm bảng từ vựng

**Hoàn thiện `CLAUDE.md`**

- [x] Thêm cách tra tài liệu, công nghệ, quy tắc không được sai, bảo vệ dữ liệu thật, điều kiện xong, khi nào gọi subagent, Git
- [x] Kiểm tra bằng `/doctor`: bỏ bảng subagent vì trùng mô tả của từng agent

**Không commit biến môi trường**

- [x] Tạo `.gitignore`: `.env`, khoá, bản sao lưu, file build .NET và React
- [x] Thêm quy tắc biến môi trường và bí mật vào `.claude/CLAUDE.md`

**Tài liệu 1.8: chủ tiệm trả lời về bán khi mất mạng**

- [x] Ghi nhận đồng ý N20–N22 và N24–N29
- [x] Thêm quy tắc tự lưu và quy trình ghi giấy khi cúp điện (mục 4.10), trường hợp 41 (mục 12)
- [x] Thêm câu hỏi N30

**Tài liệu 1.7: rà soát và sửa 14 điểm**

- [x] Chống trùng phiếu quỹ; đơn ghi nợ mất mạng; gửi hộ đơn chờ; mốc giờ đơn ngoại tuyến; hoàn kho khi huỷ
- [x] Tồn ban đầu; đơn vướng lệch tiền; thứ tự kiểm tra thanh toán 7 bước; đăng xuất; chia phần lệch giảm giá
- [x] Thêm bảng `bo_dem`, `thiet_bi`; nhật ký; sửa khách hàng; NT24–NT26
- Chi tiết từng điểm: [nhật ký rà soát](2026-12-03-ra-soat-thiet-ke-1.7.md)

**Skill và subagent cho Claude**

- [x] Cài 24 skill vào `.claude/skills/`; nguồn ghi ở `skills-lock.json`
- [x] Tạo 8 subagent trong `.claude/agents/`:

| Subagent | Việc |
|---|---|
| `system-architect` | Kiến trúc hệ thống |
| `code-reviewer` | Chất lượng code |
| `security-auditor` | Bảo mật, phân quyền |
| `business-rules-reviewer` | Tiền, nợ, quỹ, kho, đồng bộ |
| `database-reviewer` | Dữ liệu, truy vấn |
| `ui-reviewer` | Giao diện, khả năng tiếp cận |
| `performance-reviewer` | Tốc độ |
| `test-engineer` | Viết và chạy test; agent duy nhất được sửa file |

- Không cài: `pwa-development` (lưu cả dữ liệu cấm lên điện thoại), `modular-slices` (trái mục 4.3), `supply-chain-risk-auditor` (không hỗ trợ NuGet), `security-review` của Sentry (trùng tên lệnh có sẵn), `improve-codebase-architecture` (cần có code; xem lại sau giai đoạn 2)
- Lưu ý: `architecture-advisor` mặc định modular slices và JWT, trái tài liệu. Hỏi kiến trúc qua `system-architect`

## Cách ghi

Mỗi lần thay đổi: thêm dòng vào ngày tương ứng ở "Đã thực hiện", sửa "Hiện trạng" và đánh dấu "Việc tiếp theo". Thay đổi lớn thì tạo file riêng `work/NĂM-THÁNG-NGÀY-tên.md` và dẫn liên kết.
