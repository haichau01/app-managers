import { Link } from 'react-router'
import { syncPath } from './offlineSyncPaths'
import { useOfflineOrders } from './useOfflineOrders'
import './offlineSync.css'

/**
 * Lối vào M25 ở M08: luôn có, để sau khi có điện lại kiểm tra "Mọi đơn đã đồng bộ" (mục 4.10, ghi giấy bước 3).
 * Không còn đơn thì ghi nhạt cho đỡ rối; còn đơn thì hiện màu cảnh báo (8.1).
 */
export function SyncLink() {
  const waitingCount = useOfflineOrders().data?.length ?? 0
  if (waitingCount === 0) {
    return (
      <Link className="button sync-done" to={syncPath}>
        Đã đồng bộ hết ✓
      </Link>
    )
  }
  return (
    <Link className="button sync-warning" to={syncPath}>
      {waitingCount} đơn chờ đồng bộ ›
    </Link>
  )
}
