# Cài trên VPS

Cài app để dùng thật trên một máy chủ thuê, vào được từ mọi nơi có Internet. Chứng chỉ HTTPS miễn phí, tự cấp và tự gia hạn; điện thoại không phải cài gì thêm.

Thay các giá trị ví dụ bằng của bạn:

| Ví dụ | Nghĩa |
|---|---|
| `203.0.113.10` | IP công cộng của VPS |
| `admin` | Tên đăng nhập VPS |
| `1.0.0` | Phiên bản cần cài, xem [CHANGELOG](../../CHANGELOG.md) |

> **Nên có tên miền trước ngày bán thật.** Không có thì dùng IP vẫn được. Nhưng đổi địa chỉ sau này thì mọi điện thoại phải đăng nhập và cài lại app.

## 1. Cần có trước

- VPS Ubuntu 24.04, từ 2 vCPU, 2 GB RAM, 40 GB SSD, IPv4 công cộng **cố định**. CPU x86-64 hay ARM đều được.
- Máy tính Windows có Docker Desktop, Git và repo này, để build app. Không build trên VPS vì dễ thiếu RAM.
- Các giá trị sao lưu: làm [phần 2 của hướng dẫn sao lưu](backup-and-restore.md#2-bật-sao-lưu-tự-động). Chỉ chạy thử thì bỏ qua, xem phần 6.

## 2. Chuẩn bị VPS (một lần)

1. **Khoá đăng nhập.** Trên máy Windows chạy `ssh-keygen -t ed25519`, dán nội dung file `.pub` vào trang quản lý VPS, rồi vào thử: `ssh admin@203.0.113.10`. Các lệnh sau chạy trên VPS.

2. **Cập nhật và cài gói cần thiết:**

   ```bash
   sudo apt update && sudo apt upgrade -y
   sudo apt install -y ca-certificates curl ufw unattended-upgrades
   ```

3. **Tường lửa.** Nhà cung cấp có tường lửa riêng trên trang quản lý thì cũng mở cổng 80 và 443 ở đó. SSH không dùng cổng 22 thì thay `OpenSSH` bằng cổng của bạn, ví dụ `2222/tcp`.

   ```bash
   sudo ufw allow OpenSSH
   sudo ufw allow 80/tcp
   sudo ufw allow 443/tcp
   sudo ufw enable
   ```

   Tường lửa này **không chặn** được cổng do Docker mở, nên không thêm `ports:` cho cơ sở dữ liệu trong compose.

4. **Bộ nhớ phụ 2 GB**, để app không bị tắt khi thiếu RAM:

   ```bash
   sudo fallocate -l 2G /swapfile && sudo chmod 600 /swapfile
   sudo mkswap /swapfile && sudo swapon /swapfile
   echo '/swapfile none swap sw 0 0' | sudo tee -a /etc/fstab
   ```

5. **Docker:**

   ```bash
   sudo install -m 0755 -d /etc/apt/keyrings
   sudo curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
   echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/ubuntu $(. /etc/os-release && echo $VERSION_CODENAME) stable" | sudo tee /etc/apt/sources.list.d/docker.list
   sudo apt update
   sudo apt install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
   echo '{ "log-driver": "local" }' | sudo tee /etc/docker/daemon.json
   sudo systemctl restart docker
   sudo usermod -aG docker $USER
   ```

   Thoát SSH rồi vào lại. `docker compose version` phải từ 2.24.4 trở lên.

6. **Tắt đăng nhập bằng mật khẩu**, sau khi bước 1 đã vào được bằng khoá. Giữ cửa sổ đang mở, vào thử bằng cửa sổ thứ hai rồi mới đóng:

   ```bash
   echo 'PasswordAuthentication no' | sudo tee /etc/ssh/sshd_config.d/00-key-only.conf
   sudo sshd -t && sudo systemctl restart ssh
   ```

## 3. Build và chép lên VPS

Chạy PowerShell trên máy Windows, ở thư mục gốc repo. Lấy đúng mã nguồn của phiên bản bằng `git checkout v1.0.0`. Trên VPS, `uname -m` ra `aarch64` thì thay `linux/amd64` bằng `linux/arm64`:

```powershell
docker build --platform linux/amd64 -t app-managers:1.0.0 .
docker build --platform linux/amd64 -t app-managers-db:1.0.0 deploy/postgres
docker save -o "$env:TEMP\app-managers.tar" app-managers:1.0.0 app-managers-db:1.0.0
ssh admin@203.0.113.10 "mkdir -p app-managers-prod"
scp "$env:TEMP\app-managers.tar" admin@203.0.113.10:app-managers-prod/
```

Lần đầu, hoặc khi thư mục `deploy/` có thay đổi, chép thêm cấu hình:

```powershell
scp deploy/prod/compose.yml deploy/vps/compose.vps.yml deploy/vps/Caddyfile deploy/vps/.env.example admin@203.0.113.10:app-managers-prod/
scp -r deploy/postgres/initdb admin@203.0.113.10:app-managers-prod/
```

## 4. Cài app (một lần)

1. Trên VPS, nạp image và tạo file cấu hình:

   ```bash
   cd ~/app-managers-prod
   docker load -i app-managers.tar && rm app-managers.tar
   cp .env.example .env && chmod 600 .env
   chmod -R u=rwX,go=rX initdb
   nano .env
   ```

2. Trong `.env`, đặt:

   | Biến | Giá trị |
   |---|---|
   | `SITE_ADDRESS` | IP hoặc tên miền, không có `https://` |
   | `APP_VERSION` | `1.0.0` |
   | `POSTGRES_PASSWORD`, `APP_DB_PASSWORD` | Hai mật khẩu khác nhau, tạo bằng `openssl rand -hex 24` |
   | Các biến còn trống | Giá trị sao lưu đã chuẩn bị |

   Cất một bản `.env` ở nơi an toàn ngoài VPS.

3. Tạo dữ liệu và bật app:

   ```bash
   docker volume create app-managers-prod-db
   docker compose up -d --wait db
   docker compose run --rm migrate
   docker compose run --rm app init
   docker compose run --rm app create-super-admin
   docker compose up -d
   ```

   `init` tạo tiệm và chủ tiệm đầu tiên. `create-super-admin` tạo tài khoản cấp cao nhất, cần cho phòng trọ, nhật ký và tải bản sao lưu. Đặt mật khẩu dài, không dùng ở nơi khác: ai trên Internet cũng mở được trang đăng nhập.

## 5. Kiểm tra

1. `docker compose ps`: `db`, `app`, `caddy`, `backup` đều đang chạy.
2. `docker compose logs caddy | grep "obtained successfully"`: có dòng này là đã có chứng chỉ.
3. Mở `https://203.0.113.10` trên điện thoại **bằng 4G**: không có cảnh báo, đăng nhập được. Đưa app ra màn hình chính.
4. Tắt mạng trên điện thoại, mở app từ màn hình chính: vẫn bán được.
5. Sao lưu chạy được: [phần 3](backup-and-restore.md#3-kiểm-tra-và-sao-lưu-thêm) và [khôi phục thử](backup-and-restore.md#4-khôi-phục-thử).
6. Nên dùng thêm một dịch vụ theo dõi trang web có kiểm tra chứng chỉ, trỏ vào `https://203.0.113.10/api/health/database`. Chứng chỉ chỉ có hạn khoảng 6 ngày, nên gia hạn lỗi vài ngày là không vào được app.

Trước ngày bán thật, làm tiếp [việc cần làm trước ngày bán thật](operations.md#2-trước-ngày-bán-thật).

## 6. Chỉ chạy thử, không sao lưu

Chỉ nhập dữ liệu giả. Làm như phần 3 và 4, khác ba điểm:

1. Chép thêm `deploy/vps/compose.trial.yml` vào `app-managers-prod/` trên VPS.
2. Trong `.env`, đặt `COMPOSE_FILE=compose.yml:compose.vps.yml:compose.trial.yml`. Các biến sao lưu ghi `trial`.
3. Tạo volume `app-managers-trial-db` thay cho `app-managers-prod-db`.

Chuyển sang bán thật:

1. Mọi điện thoại đồng bộ hết và đăng xuất.
2. `docker compose down` (không thêm `-v`).
3. Trong `.env`, bỏ `:compose.trial.yml`, đặt hai mật khẩu mới và giá trị sao lưu thật.
4. Làm lại từ phần 4, bước 3. Bộ mới bắt đầu từ trống, không có dữ liệu thử.

## 7. Cập nhật

Xem [cập nhật app](operations.md#4-cập-nhật-app).

## 8. Đổi địa chỉ

Áp dụng khi đổi từ IP sang tên miền, hoặc đổi IP:

1. Tên miền: trỏ bản ghi A về IP của VPS, chờ `nslookup <tên miền>` ra đúng IP.
2. Ngoài giờ bán, trên **mọi** điện thoại: chờ app báo "Mọi đơn đã đồng bộ", xử lý hết đơn đang nhập, rồi đăng xuất. Đơn còn sót ở địa chỉ cũ sẽ không gửi lên được nữa.
3. Trên VPS, sửa `SITE_ADDRESS` trong `.env`, rồi `docker compose up -d`.
4. Trên từng điện thoại, mở địa chỉ mới, đăng nhập, đưa app ra màn hình chính, rồi xoá app cũ.

## 9. Lỗi khi cài

| Hiện tượng | Cách xử lý |
|---|---|
| Trình duyệt báo không an toàn hoặc không kết nối được | Xem `docker compose logs --tail 50 caddy`. Thường do cổng 80 bị tường lửa của nhà cung cấp chặn, hoặc `SITE_ADDRESS` sai. Sửa rồi chạy `docker compose up -d --force-recreate caddy`. Không thử lại liên tục, Let's Encrypt sẽ tạm chặn |
| Lần đầu bật, `db` báo `unhealthy` | Thường do giá trị R2 sai. Xem `docker compose logs db`, sửa `.env`, chạy lại `docker compose up -d --wait db` |

Lỗi khác: xem [xử lý lỗi](operations.md#5-xử-lý-lỗi).

## 10. Phần chưa kiểm tra thực tế

Đã chạy bản thử trên một VPS ARM thật, có chứng chỉ Let's Encrypt. Chưa kiểm tra: chứng chỉ tự gia hạn sau vài ngày, sao lưu lên R2 thật, tốc độ với 2 GB RAM.
