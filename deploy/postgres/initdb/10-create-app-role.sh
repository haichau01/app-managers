#!/bin/sh
# Tạo tài khoản PostgreSQL ít quyền cho app (bước 3). Quyền đọc ghi dữ liệu do lệnh migrate cấp sau mỗi lần chạy.
#
# PostgreSQL tự chạy file này khi tạo cơ sở dữ liệu mới (volume trống).
# Cơ sở dữ liệu đã có thì chạy tay một lần, không mất dữ liệu:
#   docker compose up -d db
#   docker compose exec db sh /docker-entrypoint-initdb.d/10-create-app-role.sh
# Chạy lại thì chỉ đặt lại mật khẩu theo APP_DB_PASSWORD.
set -eu

: "${APP_DB_USER:?Thiếu APP_DB_USER}"
: "${APP_DB_PASSWORD:?Thiếu APP_DB_PASSWORD trong .env}"

# Mật khẩu psql tự đọc từ biến môi trường (\getenv), không đặt trên dòng lệnh: dòng lệnh hiện trong danh sách tiến trình
psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" \
    --set=app_user="$APP_DB_USER" <<'SQL'
\getenv app_password APP_DB_PASSWORD
SELECT format('CREATE ROLE %I LOGIN', :'app_user')
WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = :'app_user')
\gexec
ALTER ROLE :"app_user" WITH LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS PASSWORD :'app_password';
SQL
