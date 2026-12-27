# Vận hành

Dành cho người quản trị bộ thật. Lệnh chạy ở **thư mục bộ thật**: `~/app-managers-prod` trên VPS, `C:\app-managers-prod` trên máy tại tiệm. Trừ khi ghi khác, lệnh giống nhau ở hai nơi.

## 1. Tài khoản

| Vai trò | Dùng để | Ai tạo |
|---|---|---|
| Cấp cao nhất | Toàn quyền rửa xe và phòng trọ, xem nhật ký, tải và nạp bản sao lưu. Chỉ có một | Lệnh `create-super-admin` |
| Chủ tiệm | Quản lý toàn bộ phần rửa xe | Lệnh `init` tạo người đầu tiên, sau đó cấp cao nhất tạo |
| Thu ngân | Bán hàng, thu tiền. Không thấy giá vốn, lợi nhuận, sổ quỹ | Chủ tiệm hoặc cấp cao nhất |
| Quản lý nhà trọ | Quản lý một nhà trọ được giao | Cấp cao nhất |

Mỗi người dùng một tài khoản riêng. Tạo, khoá tài khoản chủ tiệm và thu ngân ở **Cài đặt → Người dùng**; quản lý nhà trọ ở **Nhà trọ → Thêm → Tất cả nhà trọ**.

**Quên mật khẩu:** thu ngân thì nhờ chủ tiệm, chủ tiệm thì nhờ cấp cao nhất đặt lại ở **Cài đặt → Người dùng**. Cấp cao nhất quên, hoặc không có ai đặt lại được, thì người quản trị xác minh đúng người rồi chạy lệnh dưới. Mọi máy của người đó phải đăng nhập lại.

```bash
docker compose run --rm app reset-password
```

**Mất điện thoại:** khoá tài khoản của người dùng máy đó rồi mở khoá lại, để đăng xuất khỏi mọi máy, sau đó đổi mật khẩu.

## 2. Trước ngày bán thật

1. Nhập thông tin tiệm, hình thức thanh toán, tài khoản nhận tiền; kiểm tra giá hàng hoá mẫu; tạo tài khoản cho nhân viên.
2. Bán thử, huỷ thử, đối chiếu doanh thu và sổ quỹ.
3. Làm xong [khôi phục thử](backup-and-restore.md#4-khôi-phục-thử).
4. Xoá dữ liệu thử:
   1. Trên **mọi** máy, chờ đơn đồng bộ hết rồi đăng xuất.
   2. Chạy các lệnh dưới, bỏ dòng `rental` nếu không dùng phòng trọ. Lệnh xoá in tên tiệm và số dòng sẽ xoá; đọc kỹ rồi gõ tên cơ sở dữ liệu để xác nhận.

      ```bash
      docker compose stop app caddy
      docker compose exec backup wal-g backup-push /var/lib/postgresql/data
      docker compose run --rm migrate reset-test-data car-wash
      docker compose run --rm migrate reset-test-data rental
      docker compose up -d
      ```

      | Phần | Bị xoá | Được giữ |
      |---|---|---|
      | `car-wash` | Đơn, thanh toán, phiếu quỹ, phiếu thu nợ, phiếu kho; tồn kho và số dư quỹ về 0 | Danh mục, hàng hoá, khách, người dùng, hình thức thanh toán, tài khoản |
      | `rental` | Hợp đồng, chỉ số, hoá đơn, giao dịch quỹ khu | Khu, phòng, khách thuê, quỹ |

   3. Lệnh từ chối vì còn người đăng nhập mà máy đó không dùng được nữa: bật lại app, khoá rồi mở khoá người đó, và làm lại.
   4. Đơn bán thử gửi lên muộn sẽ vào **Chờ xử lý** với lý do "Giờ bán trước lần xoá dữ liệu thử". Chủ tiệm chọn **Bỏ**.
5. Đếm tiền và hàng. Nhập tồn ban đầu, số dư ban đầu và ngày bắt đầu của từng quỹ.
6. Chuẩn bị sổ giấy để ghi khi cúp điện lâu.

**Không chạy `reset-test-data` sau khi đã bán thật.**

## 3. Việc định kỳ

| Khi nào | Việc |
|---|---|
| Mỗi ngày | Xem email cảnh báo của healthchecks.io. Máy tại tiệm: sau khi máy khởi động lại, đăng nhập Windows và mở thử app trước giờ bán |
| Mỗi tuần | Cấp cao nhất [tải file sao lưu từ app](backup-and-restore.md#3-kiểm-tra-và-sao-lưu-thêm) |
| Mỗi tháng | Xem dung lượng ổ đĩa (VPS: `df -h`), cài bản vá hệ điều hành, build lại và cập nhật app để nhận bản vá bảo mật |
| Mỗi 6 tháng | [Khôi phục thử](backup-and-restore.md#4-khôi-phục-thử) |
| Trước khi hết hạn | Chứng chỉ của máy tại tiệm (800 ngày), tên miền, VPS |

## 4. Cập nhật app

Làm ngoài giờ bán, khi các điện thoại đã đồng bộ hết. Đọc [CHANGELOG](../../CHANGELOG.md) của bản mới trước. Mỗi lần build dùng một số phiên bản riêng, **không** dùng lại số cũ.

1. Lấy mã nguồn mới (`git fetch --tags`, rồi `git checkout v<phiên bản>`) và build với số phiên bản đó:
   - VPS: làm [phần 3 hướng dẫn VPS](install-vps.md#3-build-và-chép-lên-vps), rồi trên VPS chạy `docker load -i app-managers.tar && rm app-managers.tar`.
   - Máy tại tiệm: ở thư mục gốc repo, chạy hai lệnh `docker build` ở [phần 4 hướng dẫn máy tại tiệm](install-shop-pc.md#4-cài-app-một-lần).
2. Thư mục `deploy/` có thay đổi thì chép lại `compose.yml`, `Caddyfile` và file của VPS nếu có. Thêm biến mới từ `.env.example` vào `.env`. Trước đây đã đổi tên volume trong `compose.yml` thì sửa lại tên đó.
3. Ở thư mục bộ thật, chạy sao lưu. Chờ xong rồi **ghi lại giờ lúc đó** (bản chạy thử không sao lưu thì bỏ bước này):

   ```bash
   docker compose exec backup wal-g backup-push /var/lib/postgresql/data
   ```

4. Sửa `APP_VERSION` trong `.env`, rồi chạy:

   ```bash
   docker compose run --rm migrate
   docker compose pull caddy
   docker compose up -d
   ```

5. Mở app, đăng nhập và xem thử một đơn. Cấp cao nhất tải file sao lưu mới từ app.

**Bản mới bị lỗi:** nếu chưa chạy `migrate`, đặt lại `APP_VERSION` cũ rồi `docker compose up -d`. Đã chạy `migrate` thì [khôi phục về giờ đã ghi ở bước 3](backup-and-restore.md#6-dữ-liệu-hỏng-hoặc-cần-quay-về-một-thời-điểm).

## 5. Xử lý lỗi

Bắt đầu bằng hai lệnh:

```bash
docker compose ps
docker compose logs --tail 50 app db caddy backup
```

| Hiện tượng | Cách xử lý |
|---|---|
| Không mở được app | Máy chủ có bật, có mạng không? Máy tại tiệm: Docker Desktop đã chạy chưa, điện thoại có vào đúng Wi-Fi không? Rồi chạy `docker compose up -d` |
| Trình duyệt cảnh báo bảo mật | Chứng chỉ hết hạn hoặc chưa cài. Xem log `caddy` |
| Trang báo 400 | Địa chỉ đang mở khác `SITE_ADDRESS` hoặc `LAN_IP` trong `.env` |
| App báo lỗi sau khi cập nhật | Đã chạy `migrate` chưa? Xem log `app` |
| Email báo `WAL` lỗi | Thường do mất Internet, có mạng lại thì tự gửi bù. Còn lỗi thì xem log `db`, kiểm tra các biến `AWS_` trong `.env`. Không để kéo dài: thay đổi chưa gửi dồn lại sẽ làm đầy ổ đĩa |
| Email báo `Ban day du` lỗi | Xem log `backup` |
| Đơn bán lúc mất mạng chưa lên | Không xoá app trên điện thoại đó. Có mạng thì mở app, đơn tự gửi. Đơn bị vướng nằm ở **Chờ xử lý** của chủ tiệm |
| Máy chủ hỏng, dữ liệu sai | [Sao lưu và khôi phục](backup-and-restore.md) |

Kiểm tra nhanh từ trình duyệt: `/api/health` là app còn chạy, `/api/health/database` là app nối được cơ sở dữ liệu.

## 6. Nhận bàn giao

Người giao chuyển từng mục dưới đây, qua trình quản lý mật khẩu hoặc trực tiếp, không qua tin nhắn hay email:

- [ ] Quyền vào repo mã nguồn.
- [ ] File `.env` của bộ thật.
- [ ] Khoá mã hoá sao lưu `WALG_LIBSODIUM_KEY` và mật khẩu các file tải từ app.
- [ ] Tài khoản Cloudflare, healthchecks.io.
- [ ] VPS: tài khoản nhà cung cấp, quyền SSH, tài khoản tên miền.
- [ ] Máy tại tiệm: mật khẩu Windows, khoá khôi phục ổ đĩa, trang quản lý bộ phát Wi-Fi, USB có `root.key`.
- [ ] Tài khoản cấp cao nhất trong app.
- [ ] `APP_VERSION` đang chạy. Nếu không trùng thẻ Git nào thì kèm commit đã dùng để build.

Sau khi nhận, người mới làm:

1. [Khôi phục thử](backup-and-restore.md#4-khôi-phục-thử) để chắc khoá và bản sao lưu dùng được.
2. Đổi mật khẩu các tài khoản trên. Đổi email nhận cảnh báo.
3. Tạo token R2 mới, ghi vào `.env`, chạy `docker compose up -d`, xem sao lưu chạy được rồi mới xoá token cũ.
4. VPS: thêm khoá SSH của mình, vào thử được rồi mới xoá khoá của người cũ khỏi `~/.ssh/authorized_keys`.

**Không đổi** `WALG_LIBSODIUM_KEY` khi vẫn còn cần các bản sao lưu cũ: chúng chỉ mở được bằng khoá cũ. `POSTGRES_PASSWORD` trong `.env` chỉ có tác dụng lúc tạo cơ sở dữ liệu; sửa mỗi trong `.env` thì app không kết nối được.
