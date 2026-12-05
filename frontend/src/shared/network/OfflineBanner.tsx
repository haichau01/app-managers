import { useOnlineStatus } from './useOnlineStatus'
import './OfflineBanner.css'

/**
 * Dải vàng trên cùng khi mất mạng (mục 7.0).
 * Trước giai đoạn 4 chưa bán được khi mất mạng nên chỉ báo kiểm tra mạng (T25). Giai đoạn 4 đổi sang
 * "Đơn sẽ lưu trên máy này", thêm số đơn chờ đồng bộ và chạm để mở M25.
 */
export function OfflineBanner() {
  const isOnline = useOnlineStatus()
  if (isOnline) {
    return null
  }

  return (
    <div className="offline-banner" role="status">
      Đang ngoại tuyến. Kiểm tra kết nối mạng.
    </div>
  )
}
