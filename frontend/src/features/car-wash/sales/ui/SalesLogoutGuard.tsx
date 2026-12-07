import { useMemo, type ReactNode } from 'react'
import { LogoutGuardContext, type LogoutGuard } from '../../../auth/logoutGuard'
import { useOnlineStatus } from '../../../../shared/network/useOnlineStatus'
import { useOwnOfflineOrderCount } from '../../offline-sync/useOfflineOrders'
import { toOrderRequest } from '../domain/draftOrder'
import { clearSalesDeviceCopies } from '../infrastructure/salesDeviceCopy'
import { draftOrderStore } from '../infrastructure/draftOrderStore'
import { salesApi } from '../salesApi'
import { useDraftOrder } from './useDraftOrder'

/** Cho nút Đăng xuất biết đơn đang nhập và cách xoá dữ liệu bán hàng trên máy (N28). Đặt trong DraftOrderProvider. */
export function SalesLogoutGuard({ children }: { children: ReactNode }) {
  const { draft } = useDraftOrder()
  const isOnline = useOnlineStatus()
  const waitingSyncCount = useOwnOfflineOrderCount()

  const guard = useMemo<LogoutGuard>(
    () => ({
      hasUnfinishedOrder: draft !== null && draft.lines.length > 0,
      canSaveUnfinishedOrder: isOnline,
      saveUnfinishedOrder: async () => {
        if (draft !== null) {
          await salesApi.saveDraft(toOrderRequest(draft))
        }
      },
      waitingSyncCount,
      // Không xoá đơn chờ đồng bộ: đơn của người khác trên máy vẫn chờ người đó hoặc chủ tiệm gửi (quy tắc 10)
      clearDeviceData: async () => {
        await draftOrderStore.clearAll()
        await clearSalesDeviceCopies()
      },
    }),
    [draft, isOnline, waitingSyncCount],
  )

  return <LogoutGuardContext value={guard}>{children}</LogoutGuardContext>
}
