import { useOnlineStatus } from './useOnlineStatus'
import './OfflineBanner.css'

/**
 * Dải vàng trên cùng khi mất mạng (mục 7.0).
 * Số đơn chờ đồng bộ và chạm để mở M25 thêm khi có hàng chờ ngoại tuyến (giai đoạn 4).
 */
export function OfflineBanner() {
  const isOnline = useOnlineStatus()
  if (isOnline) {
    return null
  }

  return (
    <div className="offline-banner" role="status">
      Đang ngoại tuyến. Đơn sẽ lưu trên máy này.
    </div>
  )
}
