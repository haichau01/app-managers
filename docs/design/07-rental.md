# Phần 7: Module quản lý phòng trọ (mục 17)

[Mục lục](README.md) · Phần trước: [Công nghệ và triển khai](06-technology-and-deployment.md)

Phần này chỉ nói về phòng trọ. Quy tắc chung của app (tiền, làm tròn, thời gian, đăng nhập, nhật ký, sao lưu) vẫn theo mục 1–16, trừ chỗ ghi khác ở đây.

---

## 17. Quản lý phòng trọ

### 17.1 Phạm vi và quyết định

**Mục đích:** quản lý nhiều khu nhà trọ. Mỗi khu có phòng, khách thuê, tiền phòng, tiền điện, tiền nước, phí dịch vụ, tiền cọc, sổ quỹ và báo cáo **riêng**.

**Tên gọi trên giao diện** `[YC]`: ghi là **"Nhà trọ"**, không dùng chữ "Khu" (ví dụ "Thêm nhà trọ", "Quản lý nhà trọ"); chỗ không cần phân biệt thì bỏ hẳn. Tài liệu này vẫn viết "khu" cho ngắn. Tên do người dùng tự đặt (ví dụ "Khu A") giữ nguyên.

**Quy mô:** ít nhất 2 khu, mỗi khu khoảng 10 phòng; thêm khu và phòng bất kỳ lúc nào.

| # | Quyết định | Nguồn |
|---|---|---|
| R-Q1 | Phòng trọ là module **tách rời hoàn toàn** với rửa xe: chung một cơ sở dữ liệu, nhưng bảng riêng. Hai module không dùng dữ liệu của nhau, để sau này tách ra được | `[YC]` |
| R-Q2 | Mỗi khu **sổ quỹ riêng**: một quỹ tiền mặt và tài khoản ngân hàng riêng. Không dùng chung tài khoản ngân hàng giữa các khu | `[YC]` |
| R-Q3 | Quỹ phòng trọ và quỹ rửa xe **không liên quan nhau**: không chuyển tiền giữa hai bên, không ghi tiền bên này vào sổ bên kia | `[YC]` |
| R-Q4 | Không làm khi mất mạng. Mất mạng thì app báo, không ghi | `[YC]` |
| R-Q5 | Lưu số CCCD **và ảnh CCCD** của khách thuê (mục 17.8) | `[YC]` |
| R-Q6 | Cách tính nước, tiền phòng, kỳ hoá đơn, doanh thu, trừ cọc: theo mục 17.5, chỉnh được sau | `[ĐX]` |

**Không làm ở bản này:** giá điện bậc thang, mã QR thanh toán, khách thuê tự đăng nhập, nhắn tin tự động, hợp đồng điện tử, khai tạm trú trực tuyến, làm khi mất mạng, màn tổng hợp chung rửa xe và phòng trọ, bật tắt từng quyền nhỏ.

### 17.2 Người dùng và phân quyền

Vai trò chung của app ở mục 2.1. Phần phòng trọ:

Chủ tiệm **được giao khu** có cột quyền như Quản lý khu, chỉ ở khu được giao. Mục 17 viết "cấp cao nhất" thì hiểu là cả vai trò **Quản trị** (mục 2.1). `[YC]` Quản lý khu xem, thêm, sửa, xoá, nhân đôi, xem trước được mọi thứ trong khu của mình.

| Việc | Cấp cao nhất, Quản trị | Quản lý khu | Chủ tiệm, thu ngân rửa xe chưa được giao khu |
|---|:---:|:---:|:---:|
| Vào phòng trọ | Mọi khu | Chỉ **khu được giao** | Không |
| Thêm, sửa khu; giá điện, nước, phí dịch vụ của khu | Có | Sửa khu của mình; không tạo khu mới | Không |
| Đặt mã ngắn của khu | Chỉ lúc tạo khu; **không đổi được** sau đó | Không | Không |
| Phòng (thêm, sửa, nhân đôi), khách thuê, hợp đồng, cọc, trả phòng | Có | Có | Không |
| Xem số và ảnh CCCD | Có | Có | Không |
| Chốt chỉ số, tạo, sửa, huỷ hoá đơn | Có | Có | Không |
| Thu tiền, phiếu thu, chi, chuyển quỹ trong khu, huỷ phiếu | Có | Có | Không |
| Số dư quỹ, báo cáo của khu | Có | Có | Không |
| Chuyển quỹ giữa các khu | Có | Không | Không |
| Báo cáo tổng các khu | Có | Không | Không |
| Bật, tắt chế độ bảo trì khu | Có | Không | Không |
| Xoá, khôi phục phòng, khách thuê, tài khoản ngân hàng, phí dịch vụ **chưa dùng lần nào** (PF26) | Có | Có | Không |
| Xoá, khôi phục các mục trên khi đã dùng, hoá đơn, phiếu (PF26); xoá khu (PF25); xoá tài khoản quản lý khu; Xoá hẳn trước hạn | Có | Không | Không |
| Xoá ảnh CCCD của khách đã trả phòng | Có | Không | Không |
| Nhật ký thao tác của khu | Có | Không | Không |

- Quản lý khu **toàn quyền trong khu của mình** và không thấy gì của khu khác, kể cả tên khu khác.
- Mở dữ liệu của khu khác (gõ thẳng đường dẫn, sửa id): máy chủ trả "không tìm thấy", như không có.
- **Quyền vào phòng trọ dựa vào việc giao khu**, không dựa vào vai trò: ai được giao khu thì vào khu đó; cấp cao nhất vào mọi khu; còn lại bị chặn. Máy chủ tra mỗi yêu cầu.
- **Chế độ bảo trì khu:** cấp cao nhất bật khi cần sửa dữ liệu của khu. Trong lúc bật, quản lý khu chỉ xem được; mọi việc ghi bị từ chối với câu "Nhà trọ đang bảo trì, liên hệ quản trị". Tắt thì ghi lại bình thường. Chỉ khu đang bảo trì bị ảnh hưởng, khu khác làm việc bình thường.
- Khoá tài khoản quản lý khu, đổi khu được giao: người đó bị đăng xuất khỏi mọi máy.
- Bỏ giao khu của **chủ tiệm**: chỉ mất quyền vào phòng trọ từ yêu cầu kế tiếp; **không** đăng xuất, để máy đang bán rửa xe không bị gián đoạn và không kẹt đơn chờ đồng bộ.
- Rửa xe và phòng trọ có **hai trang quản trị riêng**: rửa xe ở M20, phòng trọ ở PM14. Mỗi trang chỉ thấy tài khoản, cài đặt, nhật ký của module mình. Nhật ký phòng trọ lưu riêng. Nhật ký cả hai bên chỉ cấp cao nhất xem được. Tài khoản cấp cao nhất không hiện ở trang nào.

### 17.3 Luồng nghiệp vụ

**Cho thuê phòng trống:**

```mermaid
flowchart LR
    A["Thêm phòng, chọn Đang thuê; hoặc mở phòng trống, bấm Cho thuê"] --> B["Gõ tên khách, giá thuê, tiền cọc, ngày vào, số điện lúc vào"]
    B --> C["Cọc vào quỹ của khu"]
    C --> D["Phòng: Đang thuê"]
```

`[YC]` Làm trên **một màn**: không phải tạo khách thuê hay hợp đồng ở bước riêng. App tự tạo hồ sơ khách và hợp đồng phía sau, trong cùng một giao dịch. CCCD, điện thoại, người ở cùng không bắt buộc, thêm sau ở chi tiết phòng.

**Hằng tháng**, mỗi khu chọn một ngày làm hoá đơn (mặc định ngày cuối tháng):

1. Chốt chỉ số điện, nước cả khu: nhập liên tiếp từng phòng trên một màn.
2. Tạo hoá đơn tháng cho mọi phòng đang thuê. Xem lại, sửa khoản cộng trừ nếu cần.
3. Gửi hoá đơn cho khách: chia sẻ ảnh hoặc chữ qua Zalo.
4. Thu tiền: đủ hoặc một phần, tiền mặt hoặc chuyển khoản vào quỹ của khu.

**Trả phòng:**

1. Chọn ngày trả, chốt chỉ số cuối.
2. App làm hoá đơn cuối: tiền phòng đủ tháng, điện nước đến số cuối, phí dịch vụ, khoản bồi thường nếu có.
3. Trừ cọc vào số còn nợ (hoá đơn cuối và nợ cũ của hợp đồng). Thừa thì trả khách bằng phiếu chi; thiếu thì khách còn nợ.
4. Hợp đồng kết thúc, phòng về Trống.

Tháng trả phòng đã có hoá đơn thì không phải huỷ trước: hoá đơn cuối thay hoá đơn đó (17.5 quy tắc 17a).

**Nhắc việc** ở tổng quan khu: phòng chưa chốt chỉ số tháng này, hoá đơn còn nợ, số phòng trống.

### 17.4 Yêu cầu chức năng

Mức ưu tiên như mục 5. Mã nghiệm thu PNT ở cuối mục này.

| Mã | Yêu cầu | Nguồn | Ưu tiên | Tiêu chí nghiệm thu |
|---|---|---|---|---|
| PF01 | Nhiều khu trọ: tên, địa chỉ, mã ngắn (dùng trong mã phiếu), giá điện, cách tính và giá nước, ngày làm hoá đơn | `[YC]` | P1 | Hai khu có giá khác nhau, hoá đơn mỗi khu dùng đúng giá của khu |
| PF02 | Phòng: mã phòng (không trùng trong khu), giá thuê niêm yết, số người tối đa, trạng thái Trống / Đang thuê / Đang sửa | `[YC]` | P1 | Không cho hai hợp đồng còn hiệu lực ở một phòng |
| PF03 | Chốt chỉ số điện, nước từng phòng từng tháng | `[YC]` | P1 | PNT03 |
| PF04 | Hoá đơn tháng từng phòng: tiền phòng, điện, nước, dịch vụ, khoản cộng trừ khác | `[YC]` | P1 | PNT01 |
| PF05 | Thu tiền hoá đơn: đủ hoặc một phần, tiền mặt hoặc chuyển khoản, vào quỹ của khu | `[YC]` | P1 | PNT04 |
| PF06 | Đã thu, còn nợ theo hoá đơn, phòng, khu | `[YC]` | P1 | PNT04 |
| PF07 | Báo cáo doanh thu riêng từng khu và tổng các khu | `[YC]` | P1 | PNT07 |
| PF08 | Khách thuê: họ tên, điện thoại, số CCCD, ảnh CCCD hai mặt, người ở cùng | `[YC]` | P1 | PNT08 |
| PF09 | Hợp đồng: phòng, khách chính, người ở cùng, ngày vào, giá thuê, tiền cọc, phí dịch vụ áp dụng, số xe | `[ĐX]` | P1 | Giá thuê hợp đồng khác giá niêm yết thì hoá đơn lấy giá hợp đồng |
| PF10 | Tiền cọc: nhận, trừ vào nợ, trả lại | `[ĐX]` | P1 | PNT05 |
| PF11 | Trả phòng: chốt số cuối, hoá đơn cuối, trừ cọc | `[ĐX]` | P1 | PNT05 |
| PF12 | Vào hoặc ra giữa kỳ: tiền phòng vẫn đủ một tháng | `[YC]` | P1 | PNT02 |
| PF13 | Phí dịch vụ của khu: theo phòng, theo người hoặc theo xe (wifi, rác, giữ xe...) | `[ĐX]` | P1 | PNT01 |
| PF14 | Nước: theo khối, theo người hoặc khoán theo phòng; mỗi khu chọn một cách | `[ĐX]` | P1 | PNT06 |
| PF15 | Chốt chỉ số và tạo hoá đơn cả khu một lần | `[ĐX]` | P2 | 10 phòng chốt và tạo hoá đơn xong trong 5 phút trên điện thoại |
| PF16 | Chia sẻ hoá đơn qua Zalo: ảnh trình bày như hoá đơn giấy, hoặc chữ để khách chép số tài khoản. Chỉ ghi phòng, không ghi tên khách | `[ĐX]` | P2 | Bấm Chia sẻ trên điện thoại mở được Zalo với nội dung hoá đơn |
| PF17 | Chi phí của khu bằng phiếu chi của quỹ khu | `[ĐX]` | P1 | Lợi nhuận khu = doanh thu − chi phí (mục 17.5) |
| PF18 | Tổng quan khu và nhắc việc (mục 17.3) | `[ĐX]` | P2 | Phòng chưa chốt chỉ số tháng này hiện trong nhắc việc |
| PF19 | Tỷ lệ lấp đầy từng khu | `[ĐX]` | P2 | Đúng số phòng Đang thuê / tổng phòng không tính Đang sửa |
| PF20 | Thay đồng hồ giữa kỳ | `[ĐX]` | P2 | PNT03 |
| PF21 | Tài khoản và phân quyền: tạo tài khoản, giao khu, khoá, chế độ bảo trì khu (mục 17.2, 2.2) | `[YC]` | P1 | PNT09 |
| PF22 | Sổ quỹ của khu: số dư ban đầu, phiếu thu, chi, chuyển quỹ giữa quỹ **cùng khu** hoặc **giữa các khu**, huỷ phiếu kèm lý do | `[YC]` | P1 | PNT07 |
| PF23 | Xuất báo cáo khu ra Excel | `[ĐX]` | P2 | File khớp số trên màn hình |
| PF24 | Xoá phòng; nhân đôi phòng; xem trước hoá đơn trước khi tạo | `[YC]` | P2 | Xoá phòng theo PF26: mất mọi hợp đồng, hoá đơn, phiếu của phòng; số phòng dùng lại được. Bản xem trước đúng bằng hoá đơn tạo ra |
| PF25 | Xoá nhà trọ | `[YC]` | P2 | Xoá thì nhà trọ vào **Thùng rác**: phải gõ lại mã; còn người thuê, nợ, cọc, tiền trong quỹ vẫn xoá được, màn hình báo trước số phòng đang thuê. Nhà trọ biến khỏi mọi trang và báo cáo, kể cả tháng cũ; số của nhà trọ khác không đổi. **Khôi phục** trong 30 ngày thì trở lại đủ như trước. Quá 30 ngày, hoặc bấm **Xoá hẳn** và gõ lại mã, thì mất mọi số liệu, không lấy lại được; lúc đó mã mới dùng lại được |
| PF26 | Xoá phòng, khách thuê, hoá đơn, phiếu, tài khoản ngân hàng, phí dịch vụ | `[YC]` | P2 | Như F54 (mục 4.12): bảng ảnh hưởng đúng bằng số thay đổi thật; khôi phục trong 30 ngày thì trở lại đủ; quá hạn thì mất hẳn. Điều kiện ở mục 17.9 |

**Nghiệm thu:**

| Mã | Tiêu chí |
|---|---|
| PNT01 | Ví dụ 1 (mục 17.6) ra đúng mọi con số |
| PNT02 | Ví dụ 2 vào giữa tháng ra đủ một tháng tiền phòng |
| PNT03 | Số mới nhỏ hơn số cũ thì báo lỗi; ví dụ thay đồng hồ ra đúng 75 kWh |
| PNT04 | Ví dụ 4 thu một phần ra đúng còn nợ, doanh thu theo tháng, tiền thu theo ngày |
| PNT05 | Ví dụ 3 trả phòng ra đúng hoá đơn cuối và tiền trả lại khách; tiền cọc không tính doanh thu |
| PNT06 | Ba cách tính nước ra đúng ví dụ 5 |
| PNT07 | Báo cáo khu A không có số của khu B; tổng các khu bằng cộng từng khu; doanh thu khác tiền thu |
| PNT08 | Quản lý khu B không xem được khách, ảnh CCCD của khu A kể cả gõ thẳng đường dẫn; ảnh không còn trên điện thoại sau khi đăng xuất |
| PNT09 | Chủ tiệm rửa xe chưa được giao khu, thu ngân không vào được phòng trọ; chủ tiệm được giao khu A vào được khu A, không vào được khu B; bỏ giao khu thì chủ tiệm mất quyền phòng trọ nhưng vẫn bán rửa xe được; quản lý khu không vào được rửa xe; khu đang bảo trì từ chối ghi |
| PNT10 | Gửi lại cùng lần thu tiền (mạng chập chờn) không ghi hai lần |

### 17.5 Quy tắc tính `[ĐX]`

**Làm tròn** như mục 6.1: đến 1 đồng, từ 0,5 trở lên làm tròn lên. Máy chủ luôn tính lại.

**Hoá đơn tháng:**

1. Một hợp đồng có tối đa một hoá đơn cho một kỳ (tháng). Kỳ là tháng của ngày làm hoá đơn.
2. Hoá đơn làm **cuối kỳ (trả sau)**: tiền phòng của kỳ, điện nước từ lần chốt trước đến lần chốt này, phí dịch vụ của kỳ.
3. Hoá đơn lưu **bản chụp** đơn giá, chỉ số, cách tính lúc tạo. Đổi giá của khu sau đó không đổi hoá đơn đã tạo.
4. Tổng hoá đơn = tiền phòng + điện + nước + dịch vụ + khoản cộng − khoản trừ; không được âm.

**Tiền phòng:**

5. Ở cả kỳ: tiền phòng = giá thuê theo hợp đồng.
6. `[YC]` Vào hoặc ra giữa kỳ: **vẫn đủ một tháng**, không chia ngày. Muốn bớt cho khách thì dùng khoản trừ trên hoá đơn. Hoá đơn lập theo cách chia ngày trước đây giữ nguyên số đã ghi.
7. Phí dịch vụ (kể cả phí theo người) tính **cả tháng**, không chia ngày. Cần chỉnh cho một phòng thì dùng khoản cộng, khoản trừ trên hoá đơn.

**Điện, nước:**

8. Tiêu thụ = số mới − số cũ. Chỉ số là số thập phân, tối đa 1 chữ số lẻ. Số mới nhỏ hơn số cũ là lỗi, trừ khi ghi thay đồng hồ.
   - Số cũ của hoá đơn đầu tiên là **chỉ số chốt lúc nhận phòng** của hợp đồng đó. Các hoá đơn sau lấy lần chốt trước của **cùng hợp đồng**. Khách cũ ra, khách mới vào cùng phòng giữa tháng thì mỗi hợp đồng tính theo chỉ số của mình.
9. Thay đồng hồ: tiêu thụ = (số cuối đồng hồ cũ − số cũ) + (số mới − số đầu đồng hồ mới).
10. Tiền điện = làm tròn(tiêu thụ × giá điện).
11. Tiền nước theo cách của khu:
    - Theo khối: làm tròn(tiêu thụ × giá nước).
    - Theo người: số người ở trong hợp đồng **lúc tạo hoá đơn** × giá mỗi người. Không chia theo ngày khi vào, ra giữa tháng; cần chỉnh thì dùng khoản cộng, khoản trừ.
    - Khoán: giá khoán mỗi phòng.

**Thu tiền và nợ:**

12. Còn nợ của hoá đơn = tổng hoá đơn − đã thu (phiếu thu có hiệu lực) − đã trừ cọc.
    - Còn nợ ở Tổng quan và danh sách phòng chỉ tính **khách đang thuê**, mọi tháng. Nợ của khách đã trả phòng xem ở lịch sử thuê của phòng, danh sách hoá đơn và báo cáo tháng.
13. Hoá đơn mới **không cộng** nợ cũ vào tổng. Nợ cũ hiện riêng trên hoá đơn để khách biết, dòng "Nợ các tháng trước".
14. Một lần thu tiền trả **hoá đơn cũ nhất trước**. Không thu quá tổng còn nợ của hợp đồng.
    - Ghi lùi ngày được như phiếu ghi tay: không ở tương lai, không trước ngày bắt đầu của quỹ. Tiền tính vào quỹ và báo cáo của ngày đã chọn.
15. Huỷ hoá đơn chỉ khi chưa thu đồng nào, **kể cả chưa trừ cọc**; đã thu thì huỷ phiếu thu trước. Huỷ phiếu thu: loại khỏi quỹ ở ngày của phiếu, nợ tăng lại. Hoá đơn đã huỷ không chặn việc tạo lại hoá đơn cùng kỳ.
    - Khách đã trả phòng thì không huỷ hoá đơn nào của hợp đồng đó, kể cả chưa thu đồng nào; muốn huỷ thì huỷ trả phòng trước.
    - Hoá đơn đã thu một phần vẫn sửa được khoản cộng, khoản trừ, miễn tổng mới không thấp hơn số đã thu.

**Tiền cọc:**

16. Nhận cọc: phiếu thu vào quỹ của khu, loại **Nhận cọc**. Không phải doanh thu.
    - Lúc tạo hợp đồng nhận đủ, một phần hoặc chưa nhận; phần thiếu nhận sau ở chi tiết phòng. Ghi lùi ngày được như quy tắc 14.
17. Trừ cọc khi trả phòng: trả vào các hoá đơn còn nợ của hợp đồng, cũ nhất trước. **Không có phiếu quỹ**, vì tiền đã nằm trong quỹ từ lúc nhận cọc.
    - **17a. Tháng trả phòng đã có hoá đơn**: hoá đơn cuối thay hoá đơn tháng đó. Hoá đơn tháng tự huỷ, phần đã thu tính vào hoá đơn cuối. Khoản cộng, khoản trừ của hoá đơn tháng điền sẵn để sửa.
    - Đã thu nhiều hơn hoá đơn cuối: trả lại phần dư cùng lúc với cọc thừa, bằng phiếu chi riêng loại **Trả lại tiền phòng**. Phiếu này trừ vào tiền đã thu, không phải chi phí. Phần dư không tự bù vào nợ tháng trước.
    - Đã có hoá đơn của tháng **sau** ngày trả thì phải huỷ hoá đơn đó trước, hoặc chọn ngày trả khác.
18. Cọc còn thừa: phiếu chi loại **Trả cọc**. Không phải chi phí.
19. Cọc đang giữ của khu = nhận cọc − đã trừ − đã trả (không tính phần đã huỷ).

**Huỷ trả phòng** `[ĐX]`: dùng khi nhập sai số cuối, ngày trả hay tiền bồi thường.

20. Trừ cọc không huỷ riêng lẻ; chỉ huỷ cùng cả lần trả phòng.
21. Điều kiện: phiếu chi Trả cọc của lần trả phòng đã huỷ (hoặc không có), và phòng chưa có hợp đồng mới (không tính hợp đồng đã xoá). Phiếu Trả lại tiền phòng không huỷ riêng, tự huỷ cùng lần trả phòng.
22. Trong **một giao dịch**: huỷ các dòng trừ cọc, huỷ hoá đơn cuối, huỷ lần chốt số cuối; hoá đơn tháng đã bị thay (nếu có) có hiệu lực trở lại; hợp đồng về Đang hiệu lực, phòng về Đang thuê. Bắt buộc ghi lý do, ghi nhật ký.
23. Sau đó làm lại trả phòng với số đúng.

**Xoá hợp đồng tạo nhầm**:

- **23a.** Chỉ xoá được hợp đồng đang hiệu lực và không còn hoá đơn chưa huỷ. Còn hoá đơn thì huỷ hoá đơn trước.
- **23b.** Trong **một giao dịch**: huỷ các phiếu Nhận cọc (quỹ giảm đúng số đó), hợp đồng thành Đã xoá, phòng về Trống. Hợp đồng và phiếu vẫn giữ để tra cứu, hồ sơ khách giữ nguyên.
- **23c.** Phải gõ lại số phòng và ghi lý do mới xoá được. Ghi nhật ký. Đã xoá thì không khôi phục, chỉ tạo hợp đồng mới.

**Báo cáo:**

24. Doanh thu của tháng = tổng các hoá đơn **có kỳ là tháng đó**, không tính hoá đơn huỷ.
25. Tiền đã thu của ngày = tổng phiếu thu tiền phòng và phần trừ cọc, trừ phiếu Trả lại tiền phòng, **theo ngày**. Khác doanh thu.
26. Chi phí của tháng = tổng phiếu chi loại Chi phí của khu, theo ngày của phiếu, không tính phiếu huỷ. Trả cọc, trả lại tiền phòng và chuyển quỹ không phải chi phí. Mọi phiếu chi ghi tay đều là Chi phí, không có loại "Chi khác".
27. Lợi nhuận khu của tháng = doanh thu − chi phí.

### 17.6 Ví dụ số

Khu A: giá điện 3.500đ/kWh; nước theo khối 15.000đ/m³; wifi 50.000đ/phòng; rác 20.000đ/phòng; giữ xe 100.000đ/xe. Phòng 101 giá thuê 2.500.000đ, cọc 2.500.000đ, 2 người, 1 xe. Tháng 12/2026 có 31 ngày.

**Ví dụ 1: cả tháng**

| Khoản | Cách tính | Tiền |
|---|---|---:|
| Tiền phòng | Cả tháng | 2.500.000 |
| Điện | (1.370 − 1.250) = 120 kWh × 3.500 | 420.000 |
| Nước | (91,5 − 85,0) = 6,5 m³ × 15.000 | 97.500 |
| Dịch vụ | 50.000 + 20.000 + 100.000 × 1 xe | 170.000 |
| **Tổng** | | **3.187.500** |

**Ví dụ 2: vào ngày 10/12**, chỉ số lúc vào: điện 2.000, nước 50,0. Cuối tháng: điện 2.080, nước 54,0.

| Khoản | Cách tính | Tiền |
|---|---|---:|
| Tiền phòng | Đủ tháng, không chia ngày | 2.500.000 |
| Điện | 80 kWh × 3.500 | 280.000 |
| Nước | 4,0 m³ × 15.000 | 60.000 |
| Dịch vụ | Cả tháng | 170.000 |
| **Tổng** | | **3.010.000** |

**Ví dụ 3: trả phòng ngày 15/12**. Phòng, giá và phí như ví dụ 1, nhưng là tình huống khác: hợp đồng từ tháng trước, đã nhận cọc 4.000.000đ, không nợ cũ; lần chốt trước (cuối tháng 11) là điện 1.370, nước 91,5. Số cuối: điện 1.420, nước 93,5. Làm hỏng khoá cửa, bồi thường 200.000đ.

| Khoản | Cách tính | Tiền |
|---|---|---:|
| Tiền phòng | Đủ tháng, không chia ngày | 2.500.000 |
| Điện | 50 kWh × 3.500 | 175.000 |
| Nước | 2,0 m³ × 15.000 | 30.000 |
| Dịch vụ | Cả tháng | 170.000 |
| Khoản cộng: bồi thường khoá | | 200.000 |
| **Tổng hoá đơn cuối** | | **3.075.000** |
| Trừ cọc | Không có phiếu quỹ | −3.075.000 |
| **Trả lại khách** | 4.000.000 − 3.075.000; phiếu chi Trả cọc | **925.000** |

Doanh thu tháng 12 của phòng: 3.075.000. Quỹ tiền mặt: +4.000.000 lúc nhận cọc, −925.000 lúc trả. Cọc đang giữ sau khi trả phòng: 0.

**Ví dụ 3a: như ví dụ 3, nhưng tháng 12 đã có hoá đơn 3.187.500 và khách đã trả đủ**

| Khoản | Cách tính | Tiền |
|---|---|---:|
| Hoá đơn cuối, thay hoá đơn tháng 12 | Như ví dụ 3 | 3.075.000 |
| Đã thu của hoá đơn tháng 12 | | −3.187.500 |
| Trừ cọc | Không còn nợ | 0 |
| Phiếu chi Trả lại tiền phòng | 3.187.500 − 3.075.000 | 112.500 |
| Phiếu chi Trả cọc | | 4.000.000 |
| **Trả lại khách** | | **4.112.500** |

Doanh thu tháng 12 của phòng: 3.075.000. Tiền đã thu: 3.187.500 − 112.500 = 3.075.000.

**Ví dụ 4: thu một phần**

| Ngày | Việc | Doanh thu | Tiền thu | Còn nợ T12 | Còn nợ T01 |
|---|---|---:|---:|---:|---:|
| 31/12 | Hoá đơn T12 (ví dụ 1) | T12: 3.187.500 | 0 | 3.187.500 | |
| 05/01 | Thu 2.000.000 tiền mặt | | 2.000.000 | 1.187.500 | |
| 31/01 | Hoá đơn T01: 3.000.000; dòng "Nợ các tháng trước 1.187.500" | T01: 3.000.000 | 0 | 1.187.500 | 3.000.000 |
| 05/02 | Thu 4.187.500 chuyển khoản; trả T12 trước | | 4.187.500 | 0 | 0 |

**Ví dụ 5: ba cách tính nước**, phòng 3 người, dùng 6,5 m³:

| Cách | Giá | Tiền nước |
|---|---|---:|
| Theo khối | 15.000đ/m³ | 97.500 |
| Theo người | 100.000đ/người | 300.000 |
| Khoán | 150.000đ/phòng | 150.000 |

**Thay đồng hồ điện:** số cũ 9.950, số cuối đồng hồ cũ 9.990, đồng hồ mới bắt đầu 0, số mới 35. Tiêu thụ = 40 + 35 = 75 kWh; tiền điện 262.500.

### 17.7 Màn hình

Theo quy tắc giao diện mục 7, 8: vùng bấm 48 × 48 px, không vỡ ở 360 px và chữ 130%, mỗi màn một nút chính, đủ trạng thái. Wireframe vẽ khi làm từng bước.

| Mã | Màn | Ai dùng |
|---|---|---|
| PM01 | Tổng quan khu: nhắc việc, doanh thu, đã thu tháng này, còn nợ của khách đang thuê, tỷ lệ lấp đầy. Cấp cao nhất có thêm chọn khu và dòng tổng | Cả hai |
| PM02 | Danh sách phòng: mã, trạng thái, khách, còn nợ; lọc Trống / Đang thuê / Còn nợ | Cả hai |
| PM03 | Chi tiết phòng: hợp đồng hiện tại, khách, chỉ số gần nhất, hoá đơn, lịch sử thuê | Cả hai |
| PM04 | Cài đặt khu: giá điện, cách tính và giá nước, phí dịch vụ, ngày làm hoá đơn, quỹ. **Là một phần của PM16**, không phải trang riêng | Cả hai |
| PM05 | Thêm, sửa phòng. Thêm phòng chọn **Đang thuê** thì ghi luôn tên khách, tiền cọc, ngày vào, số điện. Nhân đôi, xoá ở PM03 (PF24) | Cả hai |
| PM06 | Khách thuê: thông tin, CCCD, chụp ảnh hai mặt | Cả hai |
| PM07 | Cho thuê phòng: gõ thẳng tên khách (hoặc chọn khách cũ), giá thuê, tiền cọc, ngày vào, số điện; việc ít dùng gấp lại. Không hỏi ngày hết hạn; nước khoán hay theo người thì không hỏi số nước | Cả hai |
| PM08 | Chốt chỉ số cả khu: danh sách phòng, mỗi dòng ô điện và ô nước (nước khoán hay theo người thì chỉ hiện giá), nhảy ô tiếp theo bằng phím Tiếp; **Xem trước** hoá đơn trước khi tạo | Cả hai |
| PM09 | Hoá đơn tháng: tạo cho cả khu, danh sách theo kỳ, lọc Còn nợ | Cả hai |
| PM10 | Chi tiết hoá đơn: các khoản, đã thu, còn nợ; Thu tiền, Xem trước ảnh, Chia sẻ, Huỷ, Xoá (PF26, chỉ cấp cao nhất thấy) | Cả hai |
| PM11 | Trả phòng: ngày trả, số cuối, bồi thường, trừ cọc, tiền trả lại | Cả hai |
| PM12 | Sổ quỹ khu: số dư từng quỹ, giao dịch, phiếu thu, chi, chuyển quỹ | Cả hai |
| PM13 | Báo cáo khu: doanh thu theo khoản (phòng, điện, nước, dịch vụ, khác), đã thu, còn nợ, chi phí, lợi nhuận, cọc đang giữ; theo tháng. Cấp cao nhất có thêm tổng các khu | Cả hai; tổng chỉ cấp cao nhất |
| PM16 | **Quản trị khu** (gom PM04, PM15 vào một trang): cài đặt khu (thông tin, giá điện nước, ngày hoá đơn, phí dịch vụ), quỹ và tài khoản ngân hàng; nhật ký khu và nút **Xoá nhà trọ** ở đầu trang Cài đặt (PF25) chỉ cấp cao nhất thấy; **Thùng rác** của khu (PF26). Không chọn được khu khác | Quản lý khu, chủ tiệm được giao khu (khu của mình) |
| PM14 | Quản trị phòng trọ, giao diện ghi **Tất cả nhà trọ**, trang riêng, tách khỏi cài đặt rửa xe (M20): thêm khu, tài khoản quản lý khu (tạo, giao khu, khoá, đặt lại mật khẩu), bảo trì khu, nhật ký mọi khu, **Thùng rác** của mọi khu (khôi phục, xoá hẳn khu và mọi mục) | Cấp cao nhất |
| PM15 | Nhật ký khu: việc đã làm trong khu, mới nhất trước. **Là một phần của PM16** | Cấp cao nhất |

Menu của quản lý khu: Tổng quan, Phòng, Hoá đơn, Sổ quỹ, Thêm (Chốt chỉ số, Báo cáo, Cài đặt nhà trọ này PM16, Tài khoản). Nút chuyển giữa **Rửa xe** và **Nhà trọ** hiện với cấp cao nhất, Quản trị và chủ tiệm được giao khu. Trên điện thoại là dải nút **Quản trị, Rửa xe, Nhà trọ** ở đầu các trang chính (mục 3.2). Trên máy tính, hai phần dùng cùng một kiểu nút ở góc trái menu ngang: biểu tượng, tên phần đang mở và ▾; bấm mở ra phần kia.

### 17.8 Dữ liệu cá nhân và ảnh CCCD

Số và ảnh CCCD là dữ liệu cá nhân nhạy cảm (Nghị định 13/2023/NĐ-CP).

- Mục đích lưu: khai tạm trú, đối chiếu khi cần. Báo cho khách thuê là có lưu.
- Chỉ cấp cao nhất và quản lý **đúng khu đó** xem được. Ảnh trả qua đường dẫn có kiểm tra quyền, không đặt ở thư mục file công khai, không cho trình duyệt lưu đệm.
- Điện thoại không giữ ảnh và số CCCD sau khi rời màn. Không ghi số CCCD, ảnh vào log; nhật ký thao tác chỉ ghi "đã đổi CCCD".
- Ảnh lưu trong cơ sở dữ liệu, ở bảng riêng, để bản sao lưu có ảnh và tách module mang theo được ảnh. Danh sách khách không bao giờ nạp ảnh; ảnh chỉ đọc qua một đường riêng.
- Nhật ký thao tác phòng trọ chỉ cấp cao nhất xem được; quản lý khu và chủ tiệm không thấy.
- Nhà trọ sao lưu riêng được, hoặc chung một file với rửa xe (mục 4.11, M26). Chỉ file có phần nhà trọ mới có số và ảnh CCCD, kể cả ảnh đã xoá trong app sau lúc tải. File luôn mã hoá; xoá các file cũ không còn cần.
- Nhận ảnh JPEG, PNG, WebP; tối đa 2 MB mỗi ảnh; máy chủ kiểm tra đúng là ảnh. App thu nhỏ ảnh trước khi gửi.
- Khách đã trả phòng: giữ hồ sơ để tra cứu. Cấp cao nhất xoá được ảnh CCCD. Thời hạn tự xoá: câu hỏi R-X1.

### 17.9 Dữ liệu

Quy ước như mục 9.1. Mọi bảng thuộc nhóm bảng riêng `rental`; chỉ trỏ tới bảng trong nhóm này hoặc bảng người dùng của phần chung. Tên tiếng Anh theo từ vựng trong code.

| Bảng | Trường chính | Ràng buộc |
|---|---|---|
| khu_tro | ten, ma_ngan, dia_chi, gia_dien, cach_tinh_nuoc (THEO_KHOI / THEO_NGUOI / KHOAN), gia_nuoc, ngay_lam_hoa_don, dang_bao_tri, xoa_luc, nguoi_xoa_id | ma_ngan không trùng, 2–4 chữ hoa, đặt lúc tạo khu và **không sửa được** |
| phong | khu_id, ma_phong, tang_hoac_day (không bắt buộc, *1.35*), gia_thue, so_nguoi_toi_da, trang_thai | ma_phong không trùng trong khu, không tính phòng đã xoá |
| khach_thue | khu_id, ho_ten, dien_thoai, ngay_sinh (*1.35*), so_cccd | Chỉ họ tên bắt buộc |
| anh_cccd | khach_thue_id, mat (TRUOC / SAU), noi_dung, kieu_anh, kich_thuoc | ≤ 2 MB |
| phi_dich_vu | khu_id, ten, cach_tinh (THEO_PHONG / THEO_NGUOI / THEO_XE), don_gia, dang_dung | |
| hop_dong | phong_id, khach_chinh_id, ngay_vao, ngay_het_han, ngay_tra, gia_thue, tien_coc, so_nguoi (tính cả khách chính, *1.35*), so_xe, trang_thai (đang hiệu lực / đã kết thúc / đã xoá, *1.38*) | Tối đa một hợp đồng còn hiệu lực mỗi phòng |
| nguoi_o_cung | hop_dong_id, khach_thue_id | |
| phi_cua_hop_dong | hop_dong_id, phi_dich_vu_id | |
| chi_so | phong_id, hop_dong_id, ngay_chot, loai (NHAN_PHONG / DINH_KY / TRA_PHONG), dien, nuoc, la_thay_dong_ho, so_cuoi_dong_ho_cu, so_dau_dong_ho_moi, trang_thai | Một lần chốt định kỳ còn hiệu lực mỗi hợp đồng mỗi kỳ |
| hoa_don_phong | ma, hop_dong_id, ky, tong, trang_thai, ly_do_huy, hoa_don_bi_thay_id (hoá đơn tháng được hoá đơn cuối thay, *1.38*) | Một hoá đơn **chưa huỷ, chưa xoá** mỗi hợp đồng mỗi kỳ |
| dong_hoa_don_phong | hoa_don_id, loai (PHONG / DIEN / NUOC / DICH_VU / CONG / TRU), mo_ta, so_luong, don_gia, thanh_tien | Bản chụp lúc tạo |
| quy_khu | khu_id, ten, loai (TIEN_MAT / TAI_KHOAN), ten_ngan_hang, so_tai_khoan, so_du_ban_dau, ngay_bat_dau | Đúng một quỹ tiền mặt mỗi khu |
| giao_dich_quy_khu | ma_phieu, quy_id, chieu, loai (THU_TIEN_PHONG / NHAN_COC / TRA_COC / TRA_LAI_TIEN_PHONG / CHI_PHI / THU_KHAC / CHUYEN_QUY), so_tien, thoi_gian, ma_chong_trung, phieu_doi_ung_id, trang_thai | so_tien > 0; ma_chong_trung không trùng |
| phan_bo_thu | giao_dich_id hoặc tru_coc_id, hoa_don_id, so_tien | Tổng không vượt còn nợ; dòng của phiếu Trả lại tiền phòng thì trừ ra |
| tru_coc | hop_dong_id, so_tien, thoi_gian, trang_thai | Không vượt cọc đang giữ; chỉ huỷ cùng lần trả phòng |
| quan_ly_khu | nguoi_dung_id, khu_id | Mỗi người dùng một khu |
| thung_rac_khu | khu_id, loai (PHONG / KHACH_THUE / HOA_DON / PHIEU_QUY / QUY / PHI_DICH_VU), muc_id, ten, xoa_luc, nguoi_xoa_id, xoa_han_luc | Như `thung_rac` ở mục 9.3. phong, khach_thue, hop_dong, hoa_don_phong, giao_dich_quy_khu, quy_khu, phi_dich_vu trỏ về bằng `lan_xoa_id` |
| ban_ghi_da_xoa_khu | ten_bang, ban_ghi_id, ban_ghi_tao_luc | Như `ban_ghi_da_xoa` ở mục 9.3 |

- Mã phiếu theo khu, lấy từ bộ đếm chung trong cùng giao dịch: `<mã ngắn khu>-HD00001` (hoá đơn), `-PT`, `-PC`, `-CQ`. Tiền tố có mã khu nên mỗi khu một dãy số, không chung dãy với HD, PT, PC của rửa xe.
- **Xoá trong khu** (PF26) theo mục 4.12. Riêng nhà trọ:
  - Phòng: mất theo hợp đồng, hoá đơn, phiếu của phòng, và khách chỉ từng ở phòng này cùng ảnh CCCD. Khách từng ở phòng khác thì còn.
  - Khách thuê: mất theo các hợp đồng khách đứng tên, cùng hoá đơn, phiếu. Khách chỉ ở cùng thì hợp đồng giữ nguyên.
  - Hoá đơn: mất theo phiếu thu của nó. Chỉ số đã chốt giữ nguyên, tạo lại hoá đơn cùng kỳ được. Phiếu thu trả chung cho hoá đơn khác thì xoá hoặc huỷ phiếu đó trước. Khách đã trả phòng thì huỷ trả phòng trước, hoặc xoá cả phòng.
  - Phiếu: phiếu chuyển quỹ mất cả hai đầu, kể cả đầu ở khu khác. Phiếu đi cùng lần trả phòng thì huỷ trả phòng trước. Cọc đã trả lại khách thì xoá phiếu trả cọc trước.
  - Không khôi phục được khi phòng đang có người khác thuê, kỳ đó đã có hoá đơn khác, hoặc hợp đồng, chỉ số đã sửa sau khi xoá.
- **Khu trong Thùng rác** (PF25): chỉ ghi `xoa_luc`, `nguoi_xoa_id`, không đổi số liệu nào.
  - Mọi trang, báo cáo, việc ghi coi như không có khu này. Mã khu vẫn giữ chỗ.
  - Người được giao khu coi như chưa có khu; khôi phục thì vào lại được, trừ người đã được giao khu khác.
  - Phiếu chuyển quỹ nối với khu này chưa huỷ được ở khu kia, vì phải huỷ cả hai đầu.
  - Mỗi giờ máy chủ xoá hẳn các khu đã vào Thùng rác đủ 30 ngày, nhật ký ghi tên người đã bấm xoá.
- **Xoá hẳn khu** (PF25): trong một giao dịch, xoá phòng, khách thuê, ảnh CCCD, hợp đồng, chỉ số, hoá đơn, phân bổ, trừ cọc, phiếu quỹ, quỹ, phí dịch vụ và việc giao khu. Giữ lại:
  - Nhật ký, nên dòng nhật ký không buộc phải trỏ tới một khu còn tồn tại.
  - Tài khoản quản lý khu: không vào được khu nào, hiện "Chưa giao nhà trọ" ở PM14 để giao khu khác.
  - Phiếu chuyển quỹ của **khu kia**: giữ nguyên số tiền, chỉ bỏ nối với phiếu đã xoá, huỷ riêng được.
  - Bộ đếm mã: khu mới dùng lại mã cũ thì số phiếu chạy tiếp, không trùng phiếu đã in.
- **Chuyển quỹ giữa hai khu**: ghi **hai phiếu** trong một giao dịch, mỗi khu một phiếu mang mã của khu đó (`KA-CQ...` ở khu chuyển, `KB-CQ...` ở khu nhận), nối nhau qua `phieu_doi_ung_id`. Huỷ một phiếu thì huỷ cả hai. Chỉ cấp cao nhất làm, nên khu đang bảo trì không chặn việc này.
- Thu tiền, phân bổ vào hoá đơn và ghi quỹ trong **một giao dịch** cơ sở dữ liệu. Mọi việc ghi của một khu khoá **cả khu** trước, nên các lần ghi cùng khu chạy lần lượt; chuyển quỹ giữa hai khu thì khoá hai khu theo id tăng dần.

### 17.10 Các bước đã làm

| Bước | Nội dung | Xong khi |
|---|---|---|
| R1 | Chuẩn bị, mỗi việc một lần commit: (a) phần chung hiểu nhóm bảng riêng: tên ràng buộc, cấp quyền, xoá dữ liệu thử; (b) chống trùng dùng chung; (c) chặn quyền cả nhóm API rửa xe **trước** khi có vai trò mới; (d) vai trò mới, phạm vi quản lý người dùng, lọc nhật ký; (e) lệnh tạo cấp cao nhất; (f) khung module phòng trọ | PNT09 phần rửa xe; mọi nghiệm thu rửa xe vẫn đạt; cấu trúc bảng rửa xe không đổi. Sao lưu trước khi chạy migration ở bộ thật |
| R2 | Khu, phòng, phí dịch vụ; trang quản trị phòng trọ PM14 (giao khu, bảo trì khu, nhật ký riêng) (PF01, PF02, PF13, PF14, PF21) | PNT09 |
| R3 | Sổ quỹ khu (PF22) | Số dư đúng khi thu, chi, chuyển, huỷ |
| R4 | Khách thuê, CCCD, hợp đồng, nhận cọc (PF08, PF09, PF10 phần nhận) | PNT08 |
| R5 | Chốt chỉ số, hoá đơn tháng (PF03, PF04, PF12, PF15, PF20) | PNT01, PNT02, PNT03, PNT06 |
| R6 | Thu tiền, công nợ (PF05, PF06) | PNT04, PNT10 |
| R7 | Trả phòng, trả cọc (PF10, PF11) | PNT05 |
| R8 | Chi phí, báo cáo, tổng quan, xuất Excel (PF07, PF17, PF18, PF19, PF23) | PNT07 |
| R9 | Chia sẻ hoá đơn (PF16) | Thử trên điện thoại thật |

### 17.11 Câu hỏi còn mở

| # | Câu hỏi | Đang làm theo |
|---|---|---|
| R-X1 | Ảnh CCCD của khách đã trả phòng giữ bao lâu thì tự xoá? | Không tự xoá; cấp cao nhất xoá tay |
| R-X2 | Phí dịch vụ có chia theo ngày không? | Không chia; chỉnh bằng khoản cộng, khoản trừ (quy tắc 7, 11) |
| R-X3 | Quản lý khu được đổi giá điện, nước của khu mình không? | Được (toàn quyền khu) |
| R-X4 | Ai chuyển tiền giữa các khu? | Chỉ cấp cao nhất; mỗi khu một phiếu theo mã khu đó (mục 17.9) |
| R-X5 | Cách huỷ trả phòng | Theo quy tắc 20–23, chỉnh được sau |
