import { OfflineBanner } from '../../../shared/network/OfflineBanner'
import { syncPath } from './offlineSyncPaths'
import { useOfflineOrders } from './useOfflineOrders'

/** Dải ngoại tuyến của app đã đăng nhập, kèm số đơn chờ đồng bộ người này xem được (mục 7.0, M25). */
export function SyncBanner() {
  const waitingCount = useOfflineOrders().data?.length ?? 0
  return <OfflineBanner sync={{ path: syncPath, waitingCount }} />
}
