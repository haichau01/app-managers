# Phần 4: Mô hình dữ liệu, báo cáo và file xuất (mục 9–10)

[Mục lục](README.md) · Phần trước: [Màn hình và giao diện](03-screens-and-ui.md) · Phần sau: [Vận hành và kế hoạch](05-quality-and-plan.md)

---

## 9. Mô hình dữ liệu và ERD

Phần này chủ yếu dành cho lập trình viên. **ERD** là sơ đồ cho biết app lưu những loại dữ liệu nào và chúng liên quan với nhau ra sao.

### 9.1 Quy ước

- **Tiền:** số nguyên VNĐ (`bigint`).
- **Số lượng:** `decimal(10,3)`, tức số thập phân chính xác 3 chữ số. Không dùng `float` vì có thể sai số.
- **Phần trăm:** `decimal(5,2)`.
- **Thời gian:** lưu kèm múi giờ; hiển thị và chia ngày theo giờ Việt Nam. Dùng giờ máy chủ, không dùng giờ điện thoại; ngoại lệ duy nhất là giờ bán của đơn ngoại tuyến, đã chỉnh theo mục 4.10.
- Mọi bảng có `id` và `tao_luc`. Bảng sửa được có thêm `sua_luc`.
- Cột "BB" là bắt buộc. **FK** là trường trỏ tới một bảng khác.

### 9.2 Sơ đồ ERD

```mermaid
erDiagram
    NGUOI_DUNG ||--o{ DON_HANG : "tạo"
    NGUOI_DUNG ||--o{ GIAO_DICH_QUY : "tạo"
    NGUOI_DUNG ||--o{ NHAT_KY : "thực hiện"
    NGUOI_DUNG ||--o{ PHIEN_DANG_NHAP : "đăng nhập"
    THIET_BI ||--o{ PHIEN_DANG_NHAP : "dùng trên"
    THIET_BI |o--o{ DON_HANG : "bán ngoại tuyến"
    THIET_BI ||--o{ DON_CHO_XU_LY : "gửi từ"
    DON_HANG |o--o| DON_HANG : "tạo lại từ"
    NGUOI_DUNG ||--o{ DON_CHO_XU_LY : "bán"
    DON_CHO_XU_LY |o--o| DON_HANG : "ghi thành"
    THU_MUC ||--o{ SAN_PHAM : "chứa"
    THU_MUC |o--o{ THU_MUC : "cha của"
    KHACH_HANG |o--o{ DON_HANG : "mua"
    KHACH_HANG ||--o{ PHIEU_THU_NO : "trả nợ"
    PHIEU_THU_NO ||--|{ PHAN_BO_THU_NO : "chia"
    DON_HANG ||--o{ PHAN_BO_THU_NO : "được trừ nợ"
    PHIEU_THU_NO |o--o{ GIAO_DICH_QUY : "ghi quỹ"
    PHIEU_KHO ||--|{ DONG_PHIEU_KHO : "gồm"
    SAN_PHAM ||--o{ DONG_PHIEU_KHO : "nhập, kiểm"
    SAN_PHAM ||--o{ BIEN_DONG_KHO : "thay đổi tồn"
    PHIEU_KHO |o--o{ BIEN_DONG_KHO : "tạo ra"
    DON_HANG |o--o{ BIEN_DONG_KHO : "tạo ra"
    PHIEU_KHO |o--o| GIAO_DICH_QUY : "trả tiền hàng"
    SAN_PHAM ||--o{ DONG_DON_HANG : "được bán"
    THU_MUC ||--o{ DONG_DON_HANG : "danh mục lúc bán"
    DON_HANG ||--|{ DONG_DON_HANG : "gồm"
    DON_HANG ||--o{ KHOAN_THANH_TOAN : "được trả bằng"
    HINH_THUC_THANH_TOAN ||--o{ KHOAN_THANH_TOAN : "dùng"
    QUY ||--o{ KHOAN_THANH_TOAN : "nhận tiền"
    QUY |o--o{ HINH_THUC_THANH_TOAN : "mặc định"
    QUY ||--o{ GIAO_DICH_QUY : "ghi sổ"
    DON_HANG |o--o{ GIAO_DICH_QUY : "phát sinh"
    KHOAN_THANH_TOAN |o--o{ GIAO_DICH_QUY : "thu và hoàn"

    NGUOI_DUNG {
        bigint id PK
        string ten_dang_nhap UK
        string vai_tro
        string trang_thai
    }
    THIET_BI {
        bigint id PK
        string ma UK
        string ma_cai_dat UK
    }
    PHIEN_DANG_NHAP {
        bigint id PK
        bigint nguoi_dung_id FK
        bigint thiet_bi_id FK
        string ma_phien_ma_hoa UK
        datetime dung_lan_cuoi
        datetime ket_thuc_luc
    }
    THU_MUC {
        bigint id PK
        string ten
        bigint cha_id FK
        int thu_tu
        boolean dang_an
    }
    SAN_PHAM {
        bigint id PK
        string ma UK
        bigint thu_muc_id FK
        string ten
        bigint gia_ban
        boolean cho_so_luong_le
        boolean nhap_gia_khi_ban
        boolean theo_doi_ton
        decimal ton_kho
        decimal gia_von
    }
    DON_HANG {
        bigint id PK
        string ma_don UK
        string ma_hoa_don UK
        string trang_thai
        bigint phai_tra
        bigint khach_hang_id FK
        datetime hoan_tat_luc
        string ma_chong_trung UK
        string ma_lan_thanh_toan UK
        bigint tao_lai_tu_id FK
    }
    DONG_DON_HANG {
        bigint id PK
        bigint don_hang_id FK
        bigint san_pham_id FK
        bigint thu_muc_id FK
        decimal so_luong
        bigint don_gia
        bigint gia_moi
        bigint doanh_thu_thuan
        bigint gia_von
    }
    HINH_THUC_THANH_TOAN {
        bigint id PK
        string ten
        string loai
        bigint quy_mac_dinh_id FK
    }
    KHOAN_THANH_TOAN {
        bigint id PK
        bigint don_hang_id FK
        bigint hinh_thuc_id FK
        bigint quy_id FK
        bigint so_tien
    }
    QUY {
        bigint id PK
        string ten
        string loai
        bigint so_du_ban_dau
        date ngay_bat_dau
    }
    GIAO_DICH_QUY {
        bigint id PK
        string ma_phieu
        bigint quy_id FK
        string chieu
        string loai
        bigint so_tien
        datetime thoi_gian
        string trang_thai
    }
    NHAT_KY {
        bigint id PK
        bigint nguoi_dung_id FK
        string hanh_dong
        json truoc
        json sau
    }
```

Bảng `cai_dat_tiem` chỉ có một dòng. Bảng này và `bo_dem` đứng riêng, không có trong sơ đồ.

### 9.3 Chi tiết các bảng

**cai_dat_tiem:** `ten_tiem` (chuỗi 100, BB), `dia_chi` (chuỗi 200), `so_dien_thoai` (chuỗi 20).

**bo_dem: Bộ đếm mã** `[ĐX]`

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| loai | chuỗi 10 | Có | Không trùng: DH, HD, SP, PT, PC, CQ, TN, NK, KK, TD, TB |
| gia_tri | bigint | Có | Số đã cấp gần nhất, mặc định 0; tăng trong cùng transaction với bản ghi dùng mã (mục 16.2) |

**thiet_bi: Thiết bị** `[ĐX]`

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| ma | chuỗi 10 | Có | Ví dụ A3; không trùng, không dùng lại; máy chủ cấp khi đăng nhập lần đầu |
| ma_cai_dat | chuỗi 36 | Có | Không trùng; app sinh và giữ trên máy, kể cả sau khi đăng xuất. Chỉ để nhận ra thiết bị, không dùng thay đăng nhập |
| ten | chuỗi 100 | Không | Ví dụ "Android, Chrome" |

**nguoi_dung: Người dùng**

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| ten_dang_nhap | chuỗi 30 | Có | Không trùng |
| ho_dem | chuỗi 50 | Không | Họ và tên đệm, ví dụ "Nguyễn Văn". Trống thì lưu NULL |
| ten_rieng | chuỗi 50 | Có | Tên, ví dụ "Lan". Không trống. Họ tên đầy đủ là ho_dem, dấu cách, ten_rieng; không lưu riêng |
| mat_khau_ma_hoa | chuỗi | Có | Lưu dạng không đọc ngược lại được |
| vai_tro | CHU_TIEM / THU_NGAN | Có | |
| trang_thai | HOAT_DONG / KHOA | Có | |
| so_lan_sai | số nguyên | Có | Mặc định 0; về 0 khi đăng nhập đúng, hết khoá tạm hoặc được đặt lại mật khẩu |
| khoa_tam_den | thời gian | Không | Có khi sai 5 lần liên tiếp: lúc đó cộng 15 phút. Đặt lại mật khẩu thì xoá |
| xoa_luc, nguoi_xoa_id | thời gian, FK nguoi_dung | Không | Tài khoản trong Thùng rác (mục 4.12): có đủ cả hai. Trống là chưa xoá |

**phien_dang_nhap: Phiên đăng nhập** `[ĐX]`

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| nguoi_dung_id | FK nguoi_dung | Có | Mỗi thiết bị một phiên |
| thiet_bi_id | FK thiet_bi | Có | |
| ma_phien_ma_hoa | chuỗi 64 | Có | Không trùng; không lưu mã phiên gốc |
| dung_lan_cuoi | thời gian | Có | Quá 30 ngày thì phiên hết hạn |
| ket_thuc_luc | thời gian | Không | Có khi đăng xuất. Đổi hoặc đặt lại mật khẩu, khoá người dùng: kết thúc mọi phiên của người đó |

**thu_muc: Danh mục**

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| cha_id | FK thu_muc | Không | Trống là danh mục cha. Danh mục được trỏ tới phải không có cha, nên tối đa 2 cấp |
| ten | chuỗi 50 | Có | Không trùng trong cùng danh mục cha và mảng kinh doanh |
| thu_tu | số nguyên | Có | Thứ tự tab |
| dang_an | có/không | Có | Mặc định không |
| mang_kinh_doanh | chuỗi 30 | Có | Mặc định RUA_XE, xem 9.4 |

**san_pham: Hàng hoá/dịch vụ**

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| ma | chuỗi 20 | Có | SP000001, tự sinh, không trùng |
| thu_muc_id | FK thu_muc | Có | |
| ten | chuỗi 100 | Có | |
| ten_khong_dau | chuỗi 100 | Có | Viết thường, bỏ dấu, "đ" thành "d"; tự cập nhật theo tên, dùng để tìm |
| gia_ban | bigint | Có | ≥ 0; là giá gợi ý nếu `nhap_gia_khi_ban` bật |
| kieu_giam | VND / PHAN_TRAM | Không | Trống nghĩa là không giảm |
| giam_vnd | bigint | Không | Dùng khi kiểu VND |
| giam_phan_tram | decimal(5,2) | Không | Dùng khi kiểu PHAN_TRAM |
| don_vi | chuỗi 20 | Không | |
| anh | đường dẫn | Không | |
| cho_so_luong_le | có/không | Có | Mặc định không |
| nhap_gia_khi_ban | có/không | Có | Mặc định không |
| theo_doi_ton | có/không | Có | Mặc định không |
| theo_doi_tu | thời gian | Khi đang theo dõi | Lúc bật gần nhất; dùng để kiểm tra tồn ban đầu (mục 6.6) |
| ton_kho | decimal(13,3) | Có | Mặc định 0, cho phép âm; luôn bằng tổng `bien_dong_kho` |
| gia_von | decimal(15,4) | Có | Mặc định 0; một đơn vị. Theo dõi kho thì tự tính theo mục 6.6 |
| trang_thai | DANG_BAN / NGUNG_BAN | Có | |
| lan_xoa_id | FK thung_rac | Không | Lần xoá đang giữ dòng này (mục 4.12); trống là chưa xoá |

**don_hang: Đơn hàng**

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| ma_don | chuỗi 20 | Có | DH000001, không trùng |
| ma_hoa_don | chuỗi 20 | Không | HD000001, có khi hoàn tất, không trùng |
| trang_thai | LUU_TAM / HOAN_TAT / DA_HUY | Có | |
| bien_so, ten_khach, dien_thoai | chuỗi 15 / 100 / 11 | Không | |
| ten_khach_khong_dau | chuỗi 100 | Không | Như `ten_khong_dau` của hàng hoá; dùng để tìm ở M08 |
| tong_niem_yet, tong_thanh_tien | bigint | Có | |
| kieu_giam_don | VND / PHAN_TRAM | Không | |
| giam_don_phan_tram | decimal(5,2) | Không | |
| giam_don | bigint | Có | Số tiền giảm cả đơn, mặc định 0 |
| phai_tra | bigint | Có | ≥ 0 |
| khach_dua_tien_mat, tien_thoi | bigint | Có | Mặc định 0 |
| nguoi_tao_id, nguoi_thu_id, nguoi_huy_id | FK nguoi_dung | Chỉ người tạo | |
| hoan_tat_luc, huy_luc | thời gian | Không | |
| khach_hang_id | FK khach_hang | Khi ghi nợ | Biển số, tên, điện thoại vẫn lưu bản sao trong đơn |
| ghi_no | bigint | Có | Mặc định 0; phần nợ lúc hoàn tất = phải trả − tổng khoản thanh toán. Số còn nợ tính theo mục 6.5 |
| ly_do_huy | chuỗi 200 | Khi huỷ hoá đơn | |
| ma_chong_trung | chuỗi 36 | Có | Không trùng; do thiết bị sinh cho mỗi đơn mới |
| ma_lan_thanh_toan | chuỗi 36 | Khi hoàn tất | Không trùng; mã của lần thanh toán thành công, xem mục 4.3 |
| ngoai_tuyen | có/không | Có | Mặc định không `[ĐX]` |
| thiet_bi_id, ket_noi_cuoi_luc | FK thiet_bi, thời gian | Khi ngoại tuyến | Máy đã bán; giờ máy chủ của lần kết nối gần nhất trước lúc bán (mục 4.10) |
| ma_tam, dong_bo_luc | chuỗi 20, thời gian | Khi ngoại tuyến | `hoan_tat_luc` là giờ bán; `dong_bo_luc` là giờ máy chủ nhận |
| lan_xoa_id | FK thung_rac | Không | Đơn trong Thùng rác (F54); trang_thai giữ nguyên. Trống là chưa xoá |
| tao_lai_tu_id | FK don_hang | Không | Hoá đơn đã huỷ mà đơn này tạo lại từ đó; không trùng |
| phien_ban | số nguyên | Có | Tăng mỗi lần sửa; dùng để phát hiện hai máy cùng sửa |
| mang_kinh_doanh | chuỗi 30 | Có | Mặc định RUA_XE |

**dong_don_hang: Dòng đơn hàng**

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| don_hang_id, san_pham_id | FK | Có | |
| thu_tu | số nguyên | Có | Thứ tự dòng |
| thu_muc_id, ten_thu_muc | FK, chuỗi 50 | Có | **Bản sao lúc bán** |
| thu_muc_cha_id, ten_thu_muc_cha | FK, chuỗi 50 | Không | **Bản sao lúc bán**; báo cáo cấp 1 gộp theo đây |
| ma_san_pham, ten_san_pham, don_vi | chuỗi | Có, trừ đơn vị | **Bản sao lúc bán** |
| so_luong | decimal(10,3) | Có | > 0 |
| don_gia | bigint | Có | Bản sao lúc thêm vào đơn, hoặc giá nhập khi bán |
| kieu_giam | VND / PHAN_TRAM / GIA_MOI | Không | Cách người dùng đã nhập |
| giam_vnd, giam_phan_tram | bigint, decimal(5,2) | Không | |
| gia_moi | bigint | Có | Giá chuẩn để tính; 0 ≤ giá mới ≤ đơn giá |
| niem_yet, thanh_tien | bigint | Có | |
| giam_don_duoc_chia, doanh_thu_thuan | bigint | Có | |
| gia_von_don_vi, gia_von | decimal(15,4), bigint | Có | **Bản sao lúc hoàn tất**; đơn lưu tạm để 0; chỉ gửi cho chủ tiệm |
| ghi_chu | chuỗi 200 | Không | Hoặc nội dung công việc |

**hinh_thuc_thanh_toan: Hình thức thanh toán**

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| ten | chuỗi 50 | Có | Không trùng |
| loai | TIEN_MAT / CHUYEN_KHOAN | Có | |
| quy_mac_dinh_id | FK quy | Không | Tiền mặt luôn là quỹ tiền mặt. Chuyển khoản để trống thì dùng tài khoản mặc định |
| thu_tu, dang_dung | số nguyên, có/không | Có | |

**khoan_thanh_toan: Khoản thanh toán**

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| don_hang_id, hinh_thuc_id, quy_id | FK | Có | |
| ten_hinh_thuc | chuỗi 50 | Có | Bản sao lúc bán |
| so_tien | bigint | Có | > 0; số thực giữ lại, đã trừ tiền thối |

**quy: Quỹ/Tài khoản**

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| ten | chuỗi 50 | Có | Ví dụ "Tiền mặt", "Tài khoản A" |
| loai | TIEN_MAT / TAI_KHOAN | Có | Đúng một quỹ tiền mặt cho mỗi mảng kinh doanh |
| ten_ngan_hang, so_tai_khoan | chuỗi | Không | |
| so_du_ban_dau | bigint | Có | Mặc định 0, cho phép âm |
| ngay_bat_dau | ngày | Có | |
| la_mac_dinh, dang_dung | có/không | Có | Tối đa một tài khoản mặc định |
| mang_kinh_doanh | chuỗi 30 | Có | Mặc định RUA_XE |

**loai_chi: Loại chi**

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| ten | chuỗi 50 | Có | Không trùng, không phân biệt hoa thường |
| dang_dung | có/không | Có | Ngừng dùng thì không chọn được nữa |

**giao_dich_quy: Giao dịch quỹ**

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| ma_phieu | chuỗi 20 | Có | PT (thu), PC (chi), CQ (chuyển quỹ) |
| quy_id | FK quy | Có | |
| chieu | THU / CHI | Có | |
| loai | BAN_HANG / THU_NO / HOAN_TIEN / NHAP_HANG / THU_KHAC / CHI_KHAC / CHUYEN_QUY | Có | |
| so_tien | bigint | Có | > 0 |
| thoi_gian | thời gian | Có | Lúc tiền vào hoặc ra |
| noi_dung | chuỗi 200 | Có | |
| don_hang_id | FK | Khi là BAN_HANG, HOAN_TIEN | Có thêm ở THU_KHAC là phần thu dư của đơn vướng (mục 4.10) |
| khoan_thanh_toan_id | FK | Khi là BAN_HANG, hoặc HOAN_TIEN của tiền trả lúc bán | |
| phieu_thu_no_id | FK | Khi là THU_NO | |
| phan_bo_thu_no_id | FK | Khi là HOAN_TIEN của tiền thu nợ | |
| phieu_kho_id | FK | Khi là NHAP_HANG | |
| loai_chi_id | FK loai_chi | | Chỉ có ở CHI_KHAC; trống là chưa phân loại |
| ma_chong_trung | chuỗi 36 | Khi tạo thủ công ở M14 | Không trùng, trừ hai đầu của một lần chuyển quỹ |
| trang_thai | HIEU_LUC / DA_HUY | Có | |
| ly_do_huy, nguoi_huy_id, huy_luc | – | Khi huỷ | |
| lan_xoa_id | FK thung_rac | Không | Trong Thùng rác (F54); không tính vào quỹ, nợ |
| nguoi_tao_id | FK nguoi_dung | Có | |

- Chuyển quỹ gồm **2 giao dịch cùng mã CQ**: một chi ở quỹ đi, một thu ở quỹ đến.
- Ràng buộc không trùng: mỗi khoản thanh toán có tối đa 1 giao dịch BAN_HANG và 1 giao dịch HOAN_TIEN. Mỗi phiếu thu nợ có 1 giao dịch THU_NO; mỗi phân bổ có tối đa 1 HOAN_TIEN; mỗi phiếu nhập có tối đa 1 NHAP_HANG. Mã phiếu không trùng, trừ hai đầu của một lần chuyển quỹ.
- Số dư không lưu cố định mà tính từ số dư ban đầu và các giao dịch có hiệu lực.

**khach_hang: Khách hàng** `[ĐX]`

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| ten | chuỗi 100 | Có |  |
| ten_khong_dau | chuỗi 100 | Có | Như ở bảng hàng hoá |
| dien_thoai, bien_so | chuỗi 11 / 15 | Không | Cho phép nợ thì cần ít nhất một trong hai |
| cho_phep_no | có/không | Có | Mặc định không |
| dang_dung | có/không | Có |  |
| mang_kinh_doanh | chuỗi 30 | Có | Mặc định RUA_XE |

**phieu_thu_no: Phiếu thu nợ** `[ĐX]`

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| ma | chuỗi 20 | Có | TN000001, không trùng |
| khach_hang_id, hinh_thuc_id, quy_id | FK | Có |  |
| so_tien | bigint | Có | > 0; bằng tổng các phân bổ |
| khach_dua, tien_thoi | bigint | Có | Mặc định 0 |
| thoi_gian, nguoi_tao_id | thời gian, FK | Có |  |
| trang_thai | HIEU_LUC / DA_HUY | Có |  |
| ly_do_huy, nguoi_huy_id, huy_luc | – | Khi huỷ |  |
| lan_xoa_id | FK thung_rac | Không | Trong Thùng rác (F54); không tính vào quỹ, nợ |
| ma_chong_trung | chuỗi 36 | Có | Không trùng |
| cach_tru | CU_NHAT_TRUOC / MOT_HOA_DON | Có | Cách trừ người dùng chọn ở M22. MOT_HOA_DON thì có đúng một phân bổ. Dùng để so khi gửi lại cùng mã chống trùng (N31). |

**phan_bo_thu_no: Phân bổ thu nợ** `[ĐX]`

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| phieu_thu_no_id, don_hang_id | FK | Có | Không trùng cặp |
| so_tien | bigint | Có | > 0 |

**phieu_kho: Phiếu kho** `[ĐX]`

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| ma | chuỗi 20 | Có | NK (nhập), KK (kiểm), TD (tồn ban đầu) |
| loai | NHAP / KIEM_KHO / TON_DAU | Có |  |
| nha_cung_cap, ghi_chu | chuỗi 100 / 200 | Không |  |
| tong_tien | bigint | Có | Mặc định 0 |
| quy_id | FK quy | Không | Có thì tạo phiếu chi NHAP_HANG |
| trang_thai | HIEU_LUC / DA_HUY | Có |  |
| ly_do_huy, nguoi_huy_id, huy_luc | – | Khi huỷ |  |
| nguoi_tao_id | FK nguoi_dung | Có |  |
| ma_chong_trung | chuỗi 36 | Có | Không trùng |

**dong_phieu_kho: Dòng phiếu kho** `[ĐX]`

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| phieu_kho_id, san_pham_id | FK | Có |  |
| so_luong | decimal(10,3) | Có | Kiểm kho, tồn ban đầu: số thực tế |
| ton_so | decimal(13,3) | Khi kiểm kho, tồn ban đầu | Tồn theo sổ lúc lưu |
| don_gia, thanh_tien | bigint | Có | Kiểm kho: 0 |

**bien_dong_kho: Biến động kho** `[ĐX]`

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| san_pham_id | FK | Có |  |
| loai | BAN / HUY_BAN / NHAP / HUY_NHAP / KIEM_KHO / TON_DAU | Có |  |
| so_luong | decimal(13,3) | Có | Dương là vào, âm là ra |
| gia_von_don_vi | decimal(15,4) | Có |  |
| ton_sau, gia_von_sau | decimal(13,3), decimal(15,4) | Có | Để tra cứu |
| don_hang_id, phieu_kho_id | FK | Có một trong hai |  |

Biến động kho chỉ thêm, không sửa, không xoá.

**don_cho_xu_ly: Đơn đồng bộ bị vướng** `[ĐX]`

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| ma_lan_thanh_toan | chuỗi 36 | Có | Không trùng; gửi lại không tạo dòng mới |
| ma_chong_trung, ma_tam | chuỗi 36 / 20 | Có | |
| nguoi_ban_id | FK nguoi_dung | Có | |
| nguoi_gui_id | FK nguoi_dung | Có | Khác người bán khi chủ tiệm gửi hộ |
| thiet_bi_id | FK thiet_bi | Có | |
| tien_thuc_giu, tien_may_chu_tinh | bigint | Có | Để hiện và xử lý phần lệch (mục 4.10) |
| noi_dung | json | Có | Nguyên văn đơn điện thoại gửi lên |
| ly_do_vuong | chuỗi 200 | Có | |
| trang_thai | CHO / DA_GHI / DA_BO | Có | |
| don_hang_id | FK don_hang | Khi DA_GHI | Hoá đơn được tạo |
| nguoi_xu_ly_id, xu_ly_luc, ghi_chu | – | Khi đã xử lý | |

**nhat_ky: Nhật ký thay đổi**

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| nguon | NGUOI_DUNG / ADMIN / HE_THONG | Có | Ai làm thay đổi: người dùng trên app; admin chạy lệnh trên máy chủ (ví dụ đặt lại mật khẩu); hệ thống tự làm. |
| nguoi_dung_id | FK nguoi_dung | Khi NGUOI_DUNG | Trống khi ADMIN hoặc HE_THONG. |
| hanh_dong | chuỗi 50 | Có | Ví dụ HUY_HOA_DON, DOI_GIA |
| doi_tuong, doi_tuong_id | chuỗi, bigint | Có | Loại và mã bản ghi bị tác động |
| truoc, sau | json (dữ liệu dạng văn bản có cấu trúc) | Không | Không ghi mật khẩu |

Chỉ thêm, không sửa, không xoá.

**thung_rac: Thùng rác** (mục 4.12)

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| loai | HOA_DON / DON_LUU_TAM / KHACH_HANG / PHIEU_THU_NO / PHIEU_QUY / PHIEU_KHO / HANG_HOA / DANH_MUC / QUY / HINH_THUC / LOAI_CHI | Có | Mỗi lần bấm xoá là một dòng |
| muc_id, ten | bigint, chuỗi | Có | Mục được bấm xoá; tên hoặc mã để hiện và gõ lại |
| xoa_luc | thời gian | Có | Hạn khôi phục là 30 ngày từ lúc này |
| nguoi_xoa_id | FK nguoi_dung | Không | Trống với mục đã xoá trước khi có Thùng rác |
| xoa_han_luc | thời gian | Không | Đã xoá hẳn nhưng còn giữ tên cho hoá đơn, phiếu cũ |

Mọi dòng bị xoá cùng lần trỏ về đây bằng `lan_xoa_id`. Cột này có ở: don_hang, khach_hang, phieu_thu_no, giao_dich_quy, phieu_kho, san_pham, danh_muc, quy, hinh_thuc_thanh_toan, loai_chi.

**ban_ghi_da_xoa: Bản ghi đã xoá hẳn** (mục 4.11, 4.12)

| Trường | Kiểu | BB | Ghi chú |
|---|---|:---:|---|
| ten_bang, ban_ghi_id | chuỗi, bigint | Có | Chỉ số bản ghi, không có nội dung |
| ban_ghi_tao_luc | thời gian | Có | Để nhận ra đúng bản ghi khi so bản sao lưu |

### 9.4 Chuẩn bị cho mở rộng `[ĐX]`

- `mang_kinh_doanh` có ở danh mục, khách hàng, đơn hàng và quỹ. Bản đầu luôn là `RUA_XE`, không hiện trên màn hình. Sau này thêm `CA_PHE` hoặc `GIA_DUNG` thì doanh thu và quỹ tách sẵn.
- Không làm thêm gì khác cho cà phê và thiết bị gia dụng ở bản đầu.
- Để sau này chuyển dữ liệu cũ từ Excel: có thể thêm trường "nguồn dữ liệu" và "mã cũ" vào đơn hàng khi cần. Bản đầu chưa tạo.

### 9.5 Dữ liệu ban đầu

**8 danh mục**, đều là danh mục cha, chưa có danh mục con, theo thứ tự: Rửa xe, Vá vỏ, Nước hoa, Phụ tùng, Nhớt, Mỡ, Nước mát, Dịch vụ khác.

**Hình thức và quỹ:** Tiền mặt, Chuyển khoản; quỹ Tiền mặt và tài khoản tên "Ngân hàng" nhận chuyển khoản mặc định; chủ tiệm đổi tên, thêm số tài khoản sau. Tiệm chưa có hình thức thanh toán nào thì app tự thêm hai hình thức này khi mở màn bán hàng hoặc màn Hình thức thanh toán. Hình thức chủ tiệm đã ngừng dùng thì không tự bật lại.

**Loại chi:** Tiền điện, Tiền nước, Trả lương, "Ăn uống, đi chợ", Nguyên liệu rửa xe, Chi khác. App tự thêm khi mở màn tạo phiếu hoặc màn Loại chi mà chưa có loại nào.

**Hàng hoá mẫu.** Giá là giá bình quân tham khảo; **chủ tiệm phải kiểm tra trước khi dùng thật**.

| Danh mục | Hàng hoá/dịch vụ | Giá | Đơn vị | SL lẻ | Nhập giá khi bán |
|---|---|---:|---|:---:|:---:|
| Rửa xe | Trọn gói 4 | 80.000đ | lần | – | – |
| Rửa xe | Trọn gói 4 Taxi | 60.000đ | lần | – | – |
| Rửa xe | Trọn gói 5 chỗ | 90.000đ | lần | – | – |
| Rửa xe | Trọn gói 7 | 100.000đ | lần | – | – |
| Rửa xe | Trọn gói 7 Taxi | 70.000đ | lần | – | – |
| Rửa xe | Trọn gói 16 | 120.000đ | lần | – | – |
| Rửa xe | Trọn gói 18 chỗ | 130.000đ | lần | – | – |
| Rửa xe | Trọn gói 29-35 | 160.000đ | lần | – | – |
| Rửa xe | Trọn gói 39 | 170.000đ | lần | – | – |
| Rửa xe | Trọn gói 45-47 | 200.000đ | lần | – | – |
| Rửa xe | Rửa ngoài 45-47 | 120.000đ | lần | – | – |
| Rửa xe | Xe máy | 30.000đ | lần | – | – |
| Rửa xe | Xịt gầm | 80.000đ | lần | – | – |
| Nhớt | Nhớt (lít) | Chủ tiệm nhập | lít | Có | – |
| Nước mát | Nước kính | Chủ tiệm nhập | lít | Có | – |
| Dịch vụ khác | Công việc phát sinh | 10.000đ (gợi ý) | lần | – | Có |

- **"Dịch vụ khác" 10.000đ** ban đầu nằm ở nhóm Rửa xe. Theo câu trả lời A3, `[ĐX]` đưa nó sang danh mục Dịch vụ khác và đặt tên "Công việc phát sinh" để không trùng tên danh mục.
- Hàng hoá chưa có giá thì để **Ngừng bán** cho đến khi chủ tiệm nhập giá.
- Nhớt (lít) và Nước kính là hàng có tồn kho, nhưng nạp sẵn với theo dõi tồn kho **tắt**. Khi có phần kho (giai đoạn 3), chủ tiệm bật theo dõi và nhập tồn, giá vốn ban đầu.

---

## 10. Mẫu báo cáo và file xuất

### 10.1 Phần chung

Phần đầu mọi file: tên tiệm; tên báo cáo; "Từ ngày ... đến ngày ..."; bộ lọc khác nếu có; "Lập lúc 02/12/2026 21:14, người lập: ...".

| Quy tắc | Excel | PDF và bản in |
|---|---|---|
| Số | Lưu dạng số để tính tiếp được; định dạng dấu theo máy người mở | 1.500.000 và 5,5 |
| Ngày | Dạng ngày, hiện 02/12/2026 13:46 | 02/12/2026 13:46 |
| Dòng tổng | Ngay dưới tiêu đề cột, cố định khi cuộn | Ngay dưới tiêu đề cột |
| Khổ giấy | – | A4 dọc; quỹ chi tiết A4 ngang; có số trang |

File luôn xuất **toàn bộ** dữ liệu theo bộ lọc, không chỉ trang đang xem. Phần doanh thu ghi chú "Đã phân bổ giảm giá cả đơn. Không gồm hoá đơn đã huỷ".

PDF tạo từ bản in của app: người dùng chọn "Lưu thành PDF" trong hộp thoại in của trình duyệt. Số trang do trình duyệt in ở chân trang; tên file PDF gợi ý theo tên file Excel ở dưới.

Tên file: `BaoCaoQuy_2026-12-01_2026-12-01.xlsx`, `DoanhThuDanhMuc_...`, `DoanhThuHangHoa_...`, `HoaDonTheoHang_SP000014_...`.

### 10.2 Báo cáo quỹ

File Excel có 3 sheet (trang tính); PDF có 3 phần tương ứng.

**Sheet "Tiền mặt"** (số liệu theo ví dụ 6.3):

| | |
|---|---:|
| Đầu kỳ | 2.000.000 |
| Tổng thu | 500.000 |
| Tổng chi | 700.000 |
| Cuối kỳ | 1.800.000 |

| Thời gian | Mã phiếu | Nội dung | Mã hoá đơn | Quỹ | Thu | Chi | Người tạo |
|---|---|---|---|---|---:|---:|---|
| 01/12/2026 13:46 | PT000001 | Thu bán hàng | HD000001 | Tiền mặt | 500.000 | | Thu ngân |
| 01/12/2026 15:10 | PC000001 | Chi tiền điện | | Tiền mặt | | 300.000 | Chủ tiệm |
| 01/12/2026 17:30 | CQ000001 | Chuyển sang Tài khoản A | | Tiền mặt | | 400.000 | Chủ tiệm |

**Sheet "Tài khoản":** bảng đầu/thu/chi/cuối của từng tài khoản và của cả nhóm, sau đó là bảng giao dịch cùng cột.

| Thời gian | Mã phiếu | Nội dung | Mã hoá đơn | Quỹ | Thu | Chi | Người tạo |
|---|---|---|---|---|---:|---:|---|
| 01/12/2026 13:46 | PT000002 | Thu bán hàng | HD000001 | Tài khoản A | 1.000.000 | | Thu ngân |
| 01/12/2026 17:30 | CQ000001 | Nhận từ Tiền mặt | | Tài khoản A | 400.000 | | Chủ tiệm |

**Sheet "Tổng hợp":**

| Quỹ | Đầu kỳ | Tổng thu | Tổng chi | Cuối kỳ |
|---|---:|---:|---:|---:|
| Tổng quỹ | 7.000.000 | 1.500.000 | 300.000 | 8.200.000 |
| Tiền mặt | 2.000.000 | 500.000 | 700.000 | 1.800.000 |
| Tài khoản | 5.000.000 | 1.400.000 | 0 | 6.400.000 |

Dưới bảng là:
- Ghi chú: "Chuyển quỹ 400.000đ không tính vào thu/chi của Tổng quỹ".
- Bảng giao dịch chung của mọi quỹ, cùng 8 cột như trên. Giao dịch chuyển quỹ vẫn liệt kê, nội dung ghi thêm "(không tính vào tổng)".

Phiếu đã huỷ không có trong file. Giao dịch xếp từ cũ đến mới để dễ đối chiếu.

### 10.3 Báo cáo doanh thu theo danh mục

| Danh mục | SL bán | Doanh thu thuần |
|---|---:|---:|
| **Số danh mục: 2** | **6,5** | **1.500.000** |
| Nhớt | 5,5 | 1.414.286 |
| Rửa xe | 1 | 85.714 |

### 10.4 Báo cáo doanh thu theo hàng hoá

| Mã hàng | Tên hàng | SL bán | Doanh thu thuần |
|---|---|---:|---:|
| **Số mặt hàng: 2** | | **6,5** | **1.500.000** |
| SP000014 | Nhớt (lít) | 5,5 | 1.414.286 |
| SP000004 | Trọn gói 7 | 1 | 85.714 |

### 10.5 Hoá đơn chứa một hàng hoá

Hàng hoá: Nhớt (lít)

| Mã hoá đơn | Thời gian | SL | Giá trị niêm yết | Doanh thu thuần | Chênh lệch |
|---|---|---:|---:|---:|---:|
| **Số hoá đơn: 1** | | **5,5** | **1.540.000** | **1.414.286** | **125.714** |
| HD000001 | 01/12/2026 13:46 | 5,5 | 1.540.000 | 1.414.286 | 125.714 |

Các cột SL trả, Giá trị trả và Doanh thu trước khi trừ hàng trả chỉ thêm nếu sau này Q9 đổi thành Có.

Danh mục có con thì không xuất dòng cha, chỉ xuất các con và dòng "Trực tiếp" (bán ở cha), tên dạng "Nhớt > Nhớt hộp", "Nhớt > Trực tiếp"; mỗi phần doanh thu chỉ ở một dòng nên cộng cột ra đúng dòng tổng. Bật "Hiện lợi nhuận" thì 10.3–10.5 thêm cột Giá vốn và Lợi nhuận gộp.

### 10.6 Công nợ và tồn kho `[ĐX]`

| Báo cáo | Cột | Dòng tổng |
|---|---|---|
| Công nợ, tại lúc xuất | Khách, Điện thoại, Biển số, Số hoá đơn nợ, Còn nợ, Nợ từ ngày | Số khách, tổng còn nợ |
| Tồn kho, tại lúc xuất | Mã hàng, Tên hàng, Đơn vị, Tồn, Giá vốn, Giá trị tồn | Số mặt hàng, tổng giá trị tồn |

### 10.7 Khoản chi

File `KhoanChi_2026-12-01_2026-12-31.xlsx` có 2 sheet; bản in có 2 phần tương ứng. Số liệu theo quy tắc 22 mục 6.1, khớp M27.

| Sheet | Cột | Dòng tổng |
|---|---|---|
| Theo loại | Loại chi, Số phiếu, Số tiền | Số loại, tổng tiền |
| Chi tiết phiếu | Thời gian, Mã phiếu, Loại chi, Nội dung, Quỹ, Số tiền, Người tạo | Tổng tiền |

Phiếu nhập có hàng của nhiều danh mục thì mỗi danh mục một dòng, ghi phần tiền của danh mục đó.
