import { useOnlineStatus } from '../../../../shared/network/useOnlineStatus'
import type { DraftOrder } from '../domain/draftOrder'

/**
 * Bảng 4.10, M04: mất mạng vẫn thu tiền được đơn lưu tạm đã tải về, nhưng máy khác có thể cũng đang mở đơn đó.
 * Nhắc để chỉ một máy thu tiền, tránh thu khách hai lần.
 */
export function SavedOrderOfflineWarning({ draft }: { draft: DraftOrder }) {
  const isOnline = useOnlineStatus()
  if (draft.saved === null || isOnline) {
    return null
  }
  return (
    <p className="checkout-warning" role="status">
      Chỉ một máy thu tiền đơn này.
    </p>
  )
}
