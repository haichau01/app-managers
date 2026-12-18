import { Link } from 'react-router'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { syncPath } from './offlineSyncPaths'
import { useOfflineOrders } from './useOfflineOrders'
import './offlineSync.css'

/**
 * Nút nhỏ nền vàng trên thanh đầu trang khi mất mạng hoặc còn đơn chờ đồng bộ; chạm để mở M25 (mục 7, sửa ở 1.41).
 * Máy tính ghi "Ngoại tuyến · 3 chờ"; điện thoại (compact) chỉ biểu tượng và số. Trình đọc màn hình đọc đủ câu.
 * Còn đơn chờ mà máy báo có mạng (máy chủ tắt, Wi-Fi không ra ngoài) thì vẫn hiện số đơn.
 */
export function SyncStatus({ isCompact = false }: { isCompact?: boolean }) {
  const isOnline = useOnlineStatus()
  const waitingCount = useOfflineOrders().data?.length ?? 0
  if (isOnline && waitingCount === 0) {
    return null
  }

  const count = String(waitingCount)
  const spokenWaiting = `${count} đơn chờ đồng bộ`
  const spoken = isOnline
    ? spokenWaiting
    : `Đang ngoại tuyến. Đơn sẽ lưu trên máy này. ${spokenWaiting}`
  const shortText = isOnline ? `${count} chờ` : `Ngoại tuyến · ${count} chờ`

  return (
    <span role="status">
      <Link className="sync-status" to={syncPath} aria-label={spoken}>
        <OfflineIcon />
        {isCompact ? count : shortText}
      </Link>
    </span>
  )
}

function OfflineIcon() {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2.2"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      <path d="M2 8.8a15 15 0 0 1 4.2-2.6M9.6 5.2A15 15 0 0 1 22 8.8M5 12.6a10 10 0 0 1 3-1.9M13.5 10.3A10 10 0 0 1 19 12.6M8.5 16.4a5 5 0 0 1 7 0M3 3l18 18" />
      <circle cx="12" cy="20" r="1" />
    </svg>
  )
}
