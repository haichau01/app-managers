import { useMemo, type ReactNode } from 'react'
import { LogoutGuardContext, type LogoutGuard } from '../../../auth/logoutGuard'
import { useOnlineStatus } from '../../../../shared/network/useOnlineStatus'
import { toOrderRequest } from '../domain/draftOrder'
import { draftOrderStore } from '../infrastructure/draftOrderStore'
import { salesApi } from '../salesApi'
import { useDraftOrder } from './useDraftOrder'

/** Cho nút Đăng xuất biết đơn đang nhập và cách xoá dữ liệu bán hàng trên máy (N28). Đặt trong DraftOrderProvider. */
export function SalesLogoutGuard({ children }: { children: ReactNode }) {
  const { draft } = useDraftOrder()
  const isOnline = useOnlineStatus()

  const guard = useMemo<LogoutGuard>(
    () => ({
      hasUnfinishedOrder: draft !== null && draft.lines.length > 0,
      canSaveUnfinishedOrder: isOnline,
      saveUnfinishedOrder: async () => {
        if (draft !== null) {
          await salesApi.saveDraft(toOrderRequest(draft))
        }
      },
      clearDeviceData: () => draftOrderStore.clearAll(),
    }),
    [draft, isOnline],
  )

  return <LogoutGuardContext value={guard}>{children}</LogoutGuardContext>
}
