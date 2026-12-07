import { Link } from 'react-router'
import { syncPath } from './offlineSyncPaths'
import { useOfflineOrders } from './useOfflineOrders'

/** Lối vào M25 ở M08: luôn có, để sau khi có điện lại kiểm tra "Mọi đơn đã đồng bộ" (mục 4.10, ghi giấy bước 3). */
export function SyncLink() {
  const waitingCount = useOfflineOrders().data?.length ?? 0
  return (
    <Link className="button" to={syncPath}>
      Chờ đồng bộ ({waitingCount})
    </Link>
  )
}
