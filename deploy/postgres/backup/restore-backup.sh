#!/bin/sh
# Khôi phục bản sao lưu trên R2 vào thư mục dữ liệu TRỐNG (mục 11.4, 16.5). Cách dùng ở docs/ghi-chep/huong-dan-ban-that.md.
#   restore-backup                              về thời điểm mới nhất có trên R2
#   restore-backup "2026-12-20 15:30:00+07"     về đúng thời điểm này, trong khoảng còn giữ
# Xong thì chạy PostgreSQL trên thư mục này: PostgreSQL tự lấy WAL từ R2 tới thời điểm đã chọn rồi mở cho ghi.
set -eu

target_time="${1:-}"

# Lỗi đọc thư mục cũng tính là không trống (2>&1), để không ghi đè khi không xem được bên trong
if [ -e "$PGDATA" ] && [ -n "$(ls -A "$PGDATA" 2>&1)" ]; then
    echo "Thư mục dữ liệu $PGDATA không trống. Chỉ khôi phục vào volume mới, không ghi đè dữ liệu đang có." >&2
    exit 1
fi

backup_name=LATEST
if [ -n "$target_time" ]; then
    # Chỉ nhận thời điểm đọc được, và không có dấu nháy để ghi an toàn vào file cấu hình bên dưới
    case "$target_time" in
        *"'"*) echo "Thời điểm không được có dấu nháy." >&2; exit 1 ;;
    esac
    target_epoch=$(date -d "$target_time" +%s) || { echo "Không đọc được thời điểm: $target_time" >&2; exit 1; }

    # Bản đầy đủ mới nhất có trước thời điểm cần về. Đọc danh sách riêng: lỗi đọc thì dừng (set -e),
    # không báo nhầm thành "không có bản nào"
    backups=$(gosu postgres wal-g backup-list --json)
    backup_name=$(printf '%s' "$backups" | jq -r --argjson target "$target_epoch" '
        [.[] | select((.time | sub("\\.[0-9]+"; "") | fromdateiso8601) <= $target)]
        | sort_by(.time) | last | .backup_name // empty')
    if [ -z "$backup_name" ]; then
        echo "Không có bản sao lưu đầy đủ nào trước $target_time." >&2
        exit 1
    fi
fi

mkdir -p "$PGDATA"
chown postgres:postgres "$PGDATA"
chmod 700 "$PGDATA"

echo "Đang tải bản sao lưu $backup_name từ R2..."
gosu postgres wal-g backup-fetch "$PGDATA" "$backup_name"

# Báo PostgreSQL chạy khôi phục khi mở: lấy từng đoạn WAL từ R2
gosu postgres touch "$PGDATA/recovery.signal"
{
    echo "restore_command = 'wal-g wal-fetch %f %p'"
    if [ -n "$target_time" ]; then
        echo "recovery_target_time = '$target_time'"
        echo "recovery_target_action = 'promote'"
    fi
} >> "$PGDATA/postgresql.auto.conf"

echo "Đã tải xong. Chạy PostgreSQL trên thư mục này để khôi phục WAL tới thời điểm đã chọn."
