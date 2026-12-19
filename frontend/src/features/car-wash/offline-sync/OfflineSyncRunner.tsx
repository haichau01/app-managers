import { useQueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'
import { useSession } from '../../auth/session'
import { ordersQueryKey } from '../sales/salesApi'
import { syncOfflineOrders } from './offlineSync'
import { offlineOrdersQueryKey } from './useOfflineOrders'

// Hỏi lại máy chủ mỗi 30 giây khi app đang mở: vừa gửi đơn chờ, vừa đo lại giờ cho đơn bán sau đó (mục 4.10, quy tắc 3; 16.2)
const syncIntervalMs = 30_000

/**
 * Tự gửi đơn chờ khi mở app, khi có mạng lại và mỗi 30 giây (mục 4.10). Không dựa vào đồng bộ nền vì iPhone không hỗ trợ ổn
 * định: app phải đang mở. Không hiện gì.
 */
export function OfflineSyncRunner() {
  const { user } = useSession()
  const queryClient = useQueryClient()

  useEffect(() => {
    async function sync() {
      if ((await syncOfflineOrders(user.userId)) > 0) {
        await Promise.all([
          queryClient.invalidateQueries({ queryKey: offlineOrdersQueryKey }),
          queryClient.invalidateQueries({ queryKey: ordersQueryKey }),
        ])
      }
    }
    // Chạy ngầm nên không có chỗ hiện lỗi; người dùng thấy lỗi khi bấm Đồng bộ ngay ở M25
    function syncInBackground() {
      sync().catch((error: unknown) => {
        console.error('Tự gửi đơn chờ không chạy được', error)
      })
    }
    syncInBackground()
    const timer = window.setInterval(syncInBackground, syncIntervalMs)
    const onOnline = syncInBackground
    window.addEventListener('online', onOnline)
    return () => {
      window.clearInterval(timer)
      window.removeEventListener('online', onOnline)
    }
  }, [user.userId, queryClient])

  return null
}
