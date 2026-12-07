import { Link } from 'react-router'
import { useOnlineStatus } from './useOnlineStatus'
import './OfflineBanner.css'

interface OfflineBannerProps {
  /** Trong app đã đăng nhập: đường dẫn M25 và số đơn chờ đồng bộ trên máy. Màn đăng nhập không có. */
  readonly sync?: { readonly path: string; readonly waitingCount: number }
}

/**
 * Dải vàng trên cùng khi mất mạng (mục 7.0): "Đơn sẽ lưu trên máy này" kèm số đơn chờ đồng bộ, chạm để mở M25. Còn đơn
 * chờ mà máy báo có mạng (máy chủ tắt, Wi-Fi không ra ngoài) thì vẫn hiện số đơn. Màn đăng nhập chưa bán được nên chỉ
 * báo kiểm tra mạng.
 */
export function OfflineBanner({ sync }: OfflineBannerProps) {
  const isOnline = useOnlineStatus()
  if (sync === undefined) {
    return isOnline ? null : (
      <div className="offline-banner" role="status">
        Đang ngoại tuyến. Kiểm tra kết nối mạng.
      </div>
    )
  }
  if (isOnline && sync.waitingCount === 0) {
    return null
  }

  return (
    // Cả dải là một vùng chạm mở M25, dễ bấm trên điện thoại (mục 7.0)
    <div className="offline-banner offline-banner-with-link" role="status">
      <Link className="offline-banner-link" to={sync.path}>
        {!isOnline && 'Đang ngoại tuyến. Đơn sẽ lưu trên máy này. '}
        {sync.waitingCount} đơn chờ đồng bộ ›
      </Link>
    </div>
  )
}
