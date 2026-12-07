# syntax=docker/dockerfile:1
# PostgreSQL của bộ thật, có WAL-G để sao lưu liên tục lên Cloudflare R2 (mục 11.4, 16.5).
# Build ở thư mục gốc repo, cùng thẻ với image app:
#   docker build -t app-managers-db:2026-12-07 deploy/postgres
# Bộ thử vẫn dùng postgres:17-trixie, không sao lưu.

# Cùng nền với bộ thử; đổi nền thì xem ghi chú collation ở compose.yml trong repo
FROM postgres:17-trixie

# WAL-G (Apache 2.0). Đổi bản thì đổi cả hai dòng: mã sha256 lấy từ file .sha256 cùng trang phát hành.
# Bản build cho Ubuntu 24.04 chạy được trên Debian trixie (glibc mới hơn)
ARG WALG_VERSION=v3.0.10
ADD --chmod=755 --checksum=sha256:481204eec9ca4418be345eea39da8dc6ff9cbcb16c7c259294b50477dc62f377 \
    https://github.com/wal-g/wal-g/releases/download/${WALG_VERSION}/wal-g-pg-24.04-amd64 /usr/local/bin/wal-g

# curl để báo cho dịch vụ theo dõi; jq đọc danh sách bản sao lưu; chứng chỉ gốc để WAL-G và curl gọi HTTPS
RUN apt-get update \
    && apt-get install -y --no-install-recommends ca-certificates curl jq \
    && rm -rf /var/lib/apt/lists/*

COPY --chmod=755 backup/backup-loop.sh /usr/local/bin/backup-loop
COPY --chmod=755 backup/restore-backup.sh /usr/local/bin/restore-backup
