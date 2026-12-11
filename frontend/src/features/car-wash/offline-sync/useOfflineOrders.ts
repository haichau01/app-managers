import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useSession } from '../../auth/session'
import { canManageCarWash } from '../../auth/userRole'
import { visibleOfflineOrders } from './offlineOrder'
import { offlineOrderStore } from './offlineOrderStore'
import { pendingOrdersQueryKey } from './offlineSyncApi'

export const offlineOrdersQueryKey = ['car-wash', 'offline-orders'] as const

/** Đơn chờ đồng bộ trên máy mà người đang đăng nhập được xem (M25, quy tắc 10). */
export function useOfflineOrders() {
  const { user } = useSession()
  return useQuery({
    queryKey: offlineOrdersQueryKey,
    queryFn: () => offlineOrderStore.list(),
    select: (orders) => visibleOfflineOrders(orders, user.userId, canManageCarWash(user.role)),
  })
}

/** Số đơn của chính người này còn chờ: còn thì không đăng xuất được (quy tắc 7, N28). */
export function useOwnOfflineOrderCount(): number {
  const { user } = useSession()
  const query = useQuery({
    queryKey: offlineOrdersQueryKey,
    queryFn: () => offlineOrderStore.list(),
    select: (orders) => orders.filter((order) => order.sellerId === user.userId).length,
  })
  return query.data ?? 0
}

/** Thu ngân không thấy đơn người khác trên máy (quy tắc 10), chỉ biết số đơn để nhờ chủ tiệm gửi hộ. */
export function useHiddenOfflineOrderCount(): number {
  const { user } = useSession()
  const query = useQuery({
    queryKey: offlineOrdersQueryKey,
    queryFn: () => offlineOrderStore.list(),
    select: (orders) =>
      orders.length - visibleOfflineOrders(orders, user.userId, canManageCarWash(user.role)).length,
  })
  return query.data ?? 0
}

/** Hàng chờ trên máy hoặc đơn chờ xử lý vừa đổi. */
export function useRefreshOfflineOrders() {
  const queryClient = useQueryClient()
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: offlineOrdersQueryKey }),
      queryClient.invalidateQueries({ queryKey: pendingOrdersQueryKey }),
    ])
}
