#!/bin/sh
# Chạy trong container backup của bộ thật (deploy/prod/compose.yml), bằng người dùng postgres. Mỗi 5 phút:
# 1. Xem PostgreSQL gửi WAL lên R2 có lỗi không, rồi báo cho dịch vụ theo dõi. Mục 11.4: lỗi hoặc trễ quá
#    15 phút thì báo; dịch vụ theo dõi đặt chu kỳ 5 phút, cho trễ 10 phút, nên máy tắt hay mất Internet cũng được báo.
# 2. Từ 2 giờ sáng giờ Việt Nam, hôm nay chưa có bản đầy đủ thì sao lưu đầy đủ, rồi chỉ giữ 30 bản gần nhất
#    cùng WAL cần cho các bản đó (mục 11.4: giữ bản mỗi đêm 30 ngày, khôi phục theo thời điểm trong 7 ngày).
set -u

: "${HEALTHCHECK_WAL_URL:?Thiếu HEALTHCHECK_WAL_URL}"
: "${HEALTHCHECK_BACKUP_URL:?Thiếu HEALTHCHECK_BACKUP_URL}"

CHECK_INTERVAL_SECONDS=300
NIGHTLY_BACKUP_HOUR=2
FULL_BACKUPS_TO_KEEP=30
WAL_DELAY_LIMIT_MINUTES=15
SHOP_TIME_ZONE=Asia/Ho_Chi_Minh

log() {
    echo "$(date -u +%Y-%m-%dT%H:%M:%SZ) $*"
}

# Dịch vụ theo dõi kiểu healthchecks.io: gọi địa chỉ là ổn, thêm /fail là lỗi.
# Không gọi được thì chỉ ghi log: dịch vụ tự báo khi quá hạn mà không nhận được tin
notify() {
    curl -fsS -m 10 --retry 3 -o /dev/null "$1" || log "Không báo được tới dịch vụ theo dõi."
}

shop_date() {
    TZ="$SHOP_TIME_ZONE" date "$@" +%F
}

archiver_is_healthy() {
    # Chưa gửi và chưa lỗi lần nào cũng là ổn: cơ sở dữ liệu chưa có gì mới. Không kết nối được thì là lỗi
    [ "$(psql -XtAc 'SELECT last_failed_time IS NULL OR last_archived_time > last_failed_time FROM pg_stat_archiver')" = "t" ] || return 1

    # Gửi bị treo thì không có lần lỗi nào: xem còn đoạn WAL chờ gửi quá hạn không (mục 11.4).
    # Lỗi đọc thư mục cũng ra chữ, tính là không ổn (2>&1)
    [ -z "$(find "$PGDATA/pg_wal/archive_status" -name '*.ready' -mmin +"$WAL_DELAY_LIMIT_MINUTES" 2>&1)" ]
}

check_archiving() {
    if archiver_is_healthy; then
        notify "$HEALTHCHECK_WAL_URL"
        return
    fi

    log "Gửi WAL lên R2 đang lỗi, bị treo, hoặc không kết nối được cơ sở dữ liệu; xem log của db."
    notify "$HEALTHCHECK_WAL_URL/fail"
}

# Chưa có bản nào thì in chuỗi rỗng. Không đọc được danh sách thì lỗi, để không sao lưu lại mỗi 5 phút
latest_backup_time() {
    backups=$(wal-g backup-list --json) || return 1
    printf '%s' "$backups" | jq -r 'if length == 0 then "" else (sort_by(.time) | last | .time) end'
}

nightly_backup_is_due() {
    [ "$(TZ="$SHOP_TIME_ZONE" date +%-H)" -ge "$NIGHTLY_BACKUP_HOUR" ] || return 1

    if ! latest=$(latest_backup_time); then
        log "Không đọc được danh sách bản sao lưu trên R2."
        notify "$HEALTHCHECK_BACKUP_URL/fail"
        return 1
    fi

    [ -z "$latest" ] && return 0
    [ "$(shop_date -d "$latest")" != "$(shop_date)" ]
}

run_nightly_backup() {
    log "Bắt đầu sao lưu đầy đủ."
    # Lỗi thì lần kiểm tra sau (5 phút) thử lại
    if wal-g backup-push "$PGDATA" && wal-g delete retain FULL "$FULL_BACKUPS_TO_KEEP" --confirm; then
        log "Sao lưu đầy đủ xong."
        notify "$HEALTHCHECK_BACKUP_URL"
        return
    fi

    log "Sao lưu đầy đủ lỗi."
    notify "$HEALTHCHECK_BACKUP_URL/fail"
}

while true; do
    check_archiving
    if nightly_backup_is_due; then
        run_nightly_backup
    fi
    sleep "$CHECK_INTERVAL_SECONDS"
done
