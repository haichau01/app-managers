# Tài liệu thiết kế

App quản lý rửa xe và phòng trọ. Đây là tài liệu chuẩn về nghiệp vụ, màn hình và dữ liệu: code và tài liệu khác nhau thì phải xem lại, không tự coi bên nào đúng.

| Phần | Nội dung |
|---|---|
| [1. Tổng quan và nghiệp vụ](01-overview-and-business-flows.md) | Mục 1–4: phạm vi, quyết định, phân quyền, điều hướng, luồng |
| [2. Yêu cầu và tính toán](02-requirements-and-calculations.md) | Mục 5–6: yêu cầu F01–F51, nghiệm thu, công thức, ví dụ |
| [3. Màn hình và giao diện](03-screens-and-ui.md) | Mục 7–8: M01–M26, wireframe, màu, chữ, định dạng |
| [4. Dữ liệu và báo cáo](04-data-and-reports.md) | Mục 9–10: bảng dữ liệu, ERD, dữ liệu mẫu, mẫu file xuất |
| [5. Vận hành và kế hoạch](05-quality-and-plan.md) | Mục 11–15: chất lượng, lỗi, giai đoạn, đối chiếu, điểm cần xác nhận |
| [6. Công nghệ và triển khai](06-technology-and-deployment.md) | Mục 16: C#, React, máy cá nhân, VPS, sao lưu |
| [7. Phòng trọ](07-rental.md) | Mục 17: module phòng trọ, phân quyền, công thức, ví dụ, màn PM01–PM16, dữ liệu |
| [Nhật ký quyết định](decision-log.md) | Các lần đổi thiết kế T1–T82, D1–D41 và lý do |
| [Từ vựng trong code](glossary.md) | Tên tiếng Anh của bảng, cột, mã lỗi, nhật ký. Test đọc file này |
| [Quy ước code](../code-conventions.md) | Cấu trúc, quy tắc bắt buộc khi sửa code |

## Các loại mã

Chú thích trong code dùng các mã này để chỉ về tài liệu.

| Mã | Nghĩa | Ở đâu |
|---|---|---|
| Mục 1–17 | Số mục trong tài liệu | Bảng trên |
| F, PF | Yêu cầu của rửa xe, phòng trọ | Mục 5, 17.4 |
| M, PM | Màn hình của rửa xe, phòng trọ | Mục 7, 17.7 |
| NT, TC, PNT | Tiêu chí nghiệm thu | Mục 5.9; cột cuối bảng yêu cầu; mục 17.4 |
| A, Q, X, N, B, R-Q, R-X | Quyết định, đề xuất, câu hỏi | Mục 1.6, 15, 17.1, 17.11 |
| T, D | Lần đổi thiết kế | [Nhật ký quyết định](decision-log.md) |
| P01, D01... trong CSS | Bản vẽ màn hình điện thoại (P) và máy tính (D) | `docs/mockups/car-wash/`, `docs/mockups/rental/` |

Nhãn `[YC]` là yêu cầu của chủ tiệm, muốn đổi phải hỏi. `[ĐX]` là đề xuất, đổi được khi có lý do.

Tên bảng trong mục 9.3 và 17.9 viết bằng tiếng Việt (`don_hang`); tên thật trong cơ sở dữ liệu (`orders`) tra ở [từ vựng](glossary.md).

## Tìm nhanh

| Cần tìm | Mở |
|---|---|
| Quyết định và phân quyền | [Quyết định](01-overview-and-business-flows.md#16-các-quyết-định) · [Phân quyền](01-overview-and-business-flows.md#22-bảng-phân-quyền) |
| Luồng nghiệp vụ | [Trạng thái đơn hàng](01-overview-and-business-flows.md#41-trạng-thái-đơn-hàng) · [Luồng bán hàng](01-overview-and-business-flows.md#42-luồng-bán-hàng) · [Luồng thanh toán kết hợp](01-overview-and-business-flows.md#43-luồng-thanh-toán-kết-hợp) · [Luồng huỷ đơn](01-overview-and-business-flows.md#44-luồng-huỷ-đơn) · [Luồng báo cáo 3 cấp](01-overview-and-business-flows.md#45-luồng-báo-cáo-3-cấp) · [Luồng phụ thu công việc thêm](01-overview-and-business-flows.md#46-luồng-phụ-thu-công-việc-thêm) · [Luồng bắt đầu sử dụng](01-overview-and-business-flows.md#47-luồng-bắt-đầu-sử-dụng) · [Khách nợ](01-overview-and-business-flows.md#48-luồng-khách-nợ-yc-chi-tiết-đx) · [Kho, giá vốn](01-overview-and-business-flows.md#49-luồng-kho-và-giá-vốn-yc-chi-tiết-đx) · [Bán khi mất mạng](01-overview-and-business-flows.md#410-luồng-bán-khi-mất-mạng-đx) |
| Yêu cầu | [F01–F02](02-requirements-and-calculations.md#51-tài-khoản-và-phân-quyền) · [F03–F09](02-requirements-and-calculations.md#52-danh-mục-và-hàng-hoádịch-vụ) · [F10–F15](02-requirements-and-calculations.md#53-tạo-đơn-hàng) · [F16–F20](02-requirements-and-calculations.md#54-thanh-toán) · [F21–F24](02-requirements-and-calculations.md#55-danh-sách-đơn-hàng) · [F25–F29](02-requirements-and-calculations.md#56-sổ-quỹ) · [F30–F34](02-requirements-and-calculations.md#57-báo-cáo-thời-gian-xuất-file) · [F35–F38](02-requirements-and-calculations.md#58-chung) · [F39–F47](02-requirements-and-calculations.md#510-danh-mục-con-công-nợ-kho) · [F48–F49](02-requirements-and-calculations.md#511-bán-khi-mất-mạng) · [F50–F51](02-requirements-and-calculations.md#512-tải-và-nạp-bản-sao-lưu) |
| Nghiệm thu, công thức | [NT01–NT31](02-requirements-and-calculations.md#59-danh-sách-nghiệm-thu) · [Quy tắc tính](02-requirements-and-calculations.md#61-quy-tắc) · [Công nợ](02-requirements-and-calculations.md#65-công-nợ) · [Kho, giá vốn](02-requirements-and-calculations.md#66-kho-và-giá-vốn) |
| Bán hàng | [M02 Tổng quan](03-screens-and-ui.md#m02-tổng-quan) · [M03 Tạo đơn, chọn hàng hoá/dịch vụ](03-screens-and-ui.md#m03-tạo-đơn-chọn-hàng-hoádịch-vụ) · [M04 Giỏ hàng/chi tiết đơn đang tạo](03-screens-and-ui.md#m04-giỏ-hàngchi-tiết-đơn-đang-tạo) · [M05 Sửa dòng hàng](03-screens-and-ui.md#m05-sửa-dòng-hàng) · [M06 Thanh toán](03-screens-and-ui.md#m06-thanh-toán) · [M07 Thanh toán thành công](03-screens-and-ui.md#m07-thanh-toán-thành-công) · [M08 Danh sách đơn hàng](03-screens-and-ui.md#m08-danh-sách-đơn-hàng) · [M09 Chi tiết đơn và huỷ đơn](03-screens-and-ui.md#m09-chi-tiết-đơn-và-huỷ-đơn) · [M25 Chờ đồng bộ](03-screens-and-ui.md#m25-chờ-đồng-bộ-và-đơn-chờ-xử-lý) |
| Quản lý, quỹ | [M01 Đăng nhập](03-screens-and-ui.md#m01-đăng-nhập) · [M10 Quản lý danh mục](03-screens-and-ui.md#m10-quản-lý-danh-mục) · [M11 Danh sách hàng hoá và form thêm/sửa](03-screens-and-ui.md#m11-danh-sách-hàng-hoá-và-form-thêmsửa) · [M12 Sổ quỹ 3 tab](03-screens-and-ui.md#m12-sổ-quỹ-3-tab) · [M13 Chi tiết quỹ và tài khoản](03-screens-and-ui.md#m13-chi-tiết-quỹ-và-tài-khoản) · [M14 Tạo phiếu thu/chi/chuyển quỹ](03-screens-and-ui.md#m14-tạo-phiếu-thuchichuyển-quỹ) · [M20 Cài đặt](03-screens-and-ui.md#m20-cài-đặt) |
| Khách nợ, kho | [M21 Khách hàng và công nợ](03-screens-and-ui.md#m21-khách-hàng-và-công-nợ) · [M22 Thu nợ](03-screens-and-ui.md#m22-thu-nợ) · [M23 Tồn kho](03-screens-and-ui.md#m23-tồn-kho) · [M24 Phiếu kho](03-screens-and-ui.md#m24-phiếu-nhập-hàng-kiểm-kho-tồn-ban-đầu) |
| Báo cáo | [M15 Báo cáo theo danh mục (cấp 1)](03-screens-and-ui.md#m15-báo-cáo-theo-danh-mục-cấp-1) · [M16 Báo cáo theo hàng hoá (cấp 2)](03-screens-and-ui.md#m16-báo-cáo-theo-hàng-hoá-cấp-2) · [M17 Các hoá đơn chứa một hàng hoá (cấp 3)](03-screens-and-ui.md#m17-các-hoá-đơn-chứa-một-hàng-hoá-cấp-3) · [M18 Bộ chọn thời gian](03-screens-and-ui.md#m18-bộ-chọn-thời-gian) · [M19 Xuất báo cáo](03-screens-and-ui.md#m19-xuất-báo-cáo) |
| Dữ liệu | [ERD](04-data-and-reports.md#92-sơ-đồ-erd) · [Các bảng](04-data-and-reports.md#93-chi-tiết-các-bảng) · [Dữ liệu ban đầu](04-data-and-reports.md#95-dữ-liệu-ban-đầu) |
| Kế hoạch, đối chiếu | [Giai đoạn](05-quality-and-plan.md#131-bản-đầu) · [Bảng đối chiếu](05-quality-and-plan.md#14-bảng-đối-chiếu) · [Trường hợp đặc biệt](05-quality-and-plan.md#12-trường-hợp-đặc-biệt-và-cách-xử-lý-lỗi) |
| Công nghệ, máy chủ | [Công nghệ](06-technology-and-deployment.md#161-công-nghệ) · [Điểm dễ sai](06-technology-and-deployment.md#162-điểm-dễ-sai-khi-lập-trình-đx) · [Máy cá nhân](06-technology-and-deployment.md#163-giai-đoạn-a-máy-tính-cá-nhân) · [VPS, cloud](06-technology-and-deployment.md#164-giai-đoạn-b-vps-hoặc-cloud) · [Ngân sách](06-technology-and-deployment.md#167-ngân-sách-vận-hành) |
| Phòng trọ | [Quyết định](07-rental.md#171-phạm-vi-và-quyết-định) · [Phân quyền](07-rental.md#172-người-dùng-và-phân-quyền) · [Luồng](07-rental.md#173-luồng-nghiệp-vụ) · [PF01–PF23, PNT](07-rental.md#174-yêu-cầu-chức-năng) · [Quy tắc tính](07-rental.md#175-quy-tắc-tính-đx) · [Ví dụ](07-rental.md#176-ví-dụ-số) · [Màn hình](07-rental.md#177-màn-hình) · [CCCD](07-rental.md#178-dữ-liệu-cá-nhân-và-ảnh-cccd) · [Dữ liệu](07-rental.md#179-dữ-liệu) |
| Sao lưu | [Tải và nạp bản sao lưu](01-overview-and-business-flows.md#411-luồng-tải-và-nạp-bản-sao-lưu-yc-chi-tiết-đx) · [M26](03-screens-and-ui.md#m26-sao-lưu-dữ-liệu) · [Các lớp sao lưu](05-quality-and-plan.md#114-sao-lưu) · [Thực hiện](06-technology-and-deployment.md#165-thực-hiện-sao-lưu) |

Các sơ đồ viết bằng Mermaid (cách vẽ sơ đồ bằng chữ). Để thấy hình, mở file bằng công cụ hỗ trợ Mermaid, ví dụ GitHub.

## Chỗ app đang khác tài liệu

| Mục | Tài liệu ghi | App đang làm |
|---|---|---|
| 8.1, M12 | Tiền ra màu đỏ | Không tô đỏ, theo bản vẽ màn hình |
| 8.2 | Có vạch đứng trước tên trang | Điện thoại bỏ vạch ở trang có nút quay lại |
| M08 | Bấm đơn đang chờ mở thẳng M04 | Mở chi tiết đơn M09 |
| 11.5 | Ghi nhật ký khi lưu tạm, sửa và thanh toán | Chưa ghi |
| Mục 7, máy tính | Khung chi tiết cạnh danh sách ở M10, M11, M21, M23, M25 | Mở trang riêng |

Sơ đồ viết bằng Mermaid, xem được hình trên GitHub hoặc trình soạn thảo có hỗ trợ.
