# App quản lý rửa xe và phòng trọ

Ứng dụng web bán hàng và quản lý cho một tiệm rửa xe, kèm phần quản lý phòng trọ. Dùng chính trên điện thoại, cài được ra màn hình chính, bán được khi mất mạng.

| Phần | Làm được |
|---|---|
| Rửa xe | Bán hàng, thanh toán, khách nợ, hàng hoá, kho, sổ quỹ, báo cáo, xuất Excel, in |
| Phòng trọ | Khu, phòng, khách thuê, hợp đồng, tiền cọc, chốt điện nước, hoá đơn tháng, trả phòng, sổ quỹ, báo cáo |
| Chung | Người dùng và phân quyền, nhật ký, sao lưu và khôi phục |

## Bạn cần đọc gì

| Bạn muốn | Đọc |
|---|---|
| Chạy thử trên máy mình, hoặc sửa code | [Chạy thử và phát triển](docs/guides/development.md) |
| Cài để dùng thật trên VPS, vào được từ mọi nơi | [Cài trên VPS](docs/guides/install-vps.md) |
| Cài để dùng thật trên máy Windows tại tiệm, chỉ vào được qua Wi-Fi của tiệm | [Cài trên máy tại tiệm](docs/guides/install-shop-pc.md) |
| Đưa bản xem thử lên Internet, không bán thật | [Bản demo trên Render](docs/guides/demo-render.md) |
| Quản trị hằng ngày: tài khoản, cập nhật, xử lý lỗi, nhận bàn giao | [Vận hành](docs/guides/operations.md) |
| Bật sao lưu, khôi phục khi có sự cố | [Sao lưu và khôi phục](docs/guides/backup-and-restore.md) |

**Chạy thử nhanh** (cần Docker Desktop, PowerShell ở thư mục gốc repo):

```powershell
Copy-Item .env.example .env                         # rồi mở .env, đặt hai mật khẩu và LAN_IP
docker compose run --rm --build migrate             # tạo bảng dữ liệu
docker compose run --rm --build app init            # tạo tiệm và chủ tiệm đầu tiên
docker compose up -d --build                        # mở https://localhost:8443
```

**Hướng dẫn sử dụng** cho người dùng app: [bắt đầu](docs/user-guides/getting-started.md) · [thu ngân](docs/user-guides/cashier.md) · [chủ tiệm](docs/user-guides/owner.md) · [quản lý nhà trọ](docs/user-guides/rental-manager.md) · [cấp cao nhất](docs/user-guides/super-admin.md)

**Tài liệu cho người phát triển và nghiệm thu:** [thiết kế](docs/design/README.md) · [quy ước code](docs/code-conventions.md) · [lịch sử phiên bản](CHANGELOG.md) · [biên bản nghiệm thu](docs/acceptance/acceptance-report.md)

## Hệ thống gồm gì

```text
Điện thoại, máy tính ──HTTPS──> Caddy ──> App (ASP.NET Core, kèm giao diện React) ──> PostgreSQL
                                                                                         │
                                                              Cloudflare R2 <──sao lưu───┘
```

- **App:** C# trên .NET 10, React và TypeScript, đóng thành một image Docker.
- **Cơ sở dữ liệu:** PostgreSQL 17. Bộ dùng thật có thêm WAL-G để sao lưu liên tục.
- **Caddy:** nhận HTTPS và chuyển vào app. App không mở cổng ra ngoài.

| Thư mục | Nội dung |
|---|---|
| `backend/` | Mã nguồn C# và test. `Modules/CarWash` là rửa xe, `Modules/Rental` là phòng trọ, `AppManagers.Host` là nơi khởi động |
| `frontend/` | Giao diện React |
| `compose.yml`, `.env.example` | Bộ chạy thử |
| `deploy/prod/` | Cấu hình bộ dùng thật, chung cho máy tại tiệm và VPS |
| `deploy/vps/` | Phần cấu hình riêng của VPS |
| `deploy/postgres/` | Image PostgreSQL có sao lưu, script tạo tài khoản và khôi phục |
| `scripts/` | Tạo migration, chứng chỉ, dữ liệu mẫu |
| `docs/` | Hướng dẫn, tài liệu thiết kế, bản vẽ màn hình (`mockups/`) |

## Từ dùng trong tài liệu

| Từ | Nghĩa |
|---|---|
| Repo | Thư mục chứa mã nguồn này |
| Image, container | Bản đóng gói của chương trình, và chương trình đang chạy từ bản đó |
| Volume | Nơi Docker cất dữ liệu. **Xoá volume là mất dữ liệu** |
| Migration | Bước cập nhật cấu trúc cơ sở dữ liệu khi có bản app mới |
| `.env` | File chứa cấu hình và mật khẩu của từng máy, không đưa lên Git |
| Bộ thử, bộ thật | Hai bản cài tách hẳn nhau: `app-managers-dev` để thử, `app-managers-prod` để bán |
| WAL | Nhật ký thay đổi của PostgreSQL, gửi liên tục lên nơi sao lưu |

Chú thích trong code ghi "mục 4.3", "F07", "M12", "T36" là dẫn tới [tài liệu thiết kế](docs/design/README.md#các-loại-mã).

## Ba điều không được làm

1. Không chạy `docker compose down -v`, `docker volume rm`, `docker volume prune` trên máy có dữ liệu cần giữ.
2. Không đưa `.env`, khoá, chứng chỉ, bản sao lưu lên Git hay gửi qua tin nhắn.
3. Không chạy test, dữ liệu mẫu hay lệnh `reset-test-data` trên dữ liệu đang bán thật.
