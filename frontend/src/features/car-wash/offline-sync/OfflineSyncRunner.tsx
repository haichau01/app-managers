import { useQueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'
import { useSession } from '../../auth/session'
import { ordersQueryKey } from '../sales/salesApi'
import { syncOfflineOrders } from './offlineSync'
import { offlineOrdersQueryKey } from './useOfflineOrders'

// Hỏi lại máy chủ mỗi phút khi app đang mở: vừa gửi đơn chờ, vừa đo lại giờ cho đơn bán sau đó (mục 4.10, quy tắc 3)
const syncIntervalMs = 60_000

/**
 * Tự gửi đơn chờ khi mở app, khi có mạng lại và mỗi phút (mục 4.10). Không dựa vào đồng bộ nền vì iPhone không hỗ trợ ổn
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
    void sync()
    const timer = window.setInterval(() => void sync(), syncIntervalMs)
    const onOnline = () => void sync()
    window.addEventListener('online', onOnline)
    return () => {
      window.clearInterval(timer)
      window.removeEventListener('online', onOnline)
    }
  }, [user.userId, queryClient])

  return null
}
