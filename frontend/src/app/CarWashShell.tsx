import { Outlet } from 'react-router'
import { OfflineSyncRunner } from '../features/car-wash/offline-sync/OfflineSyncRunner'
import { DraftOrderProvider } from '../features/car-wash/sales/ui/DraftOrderContext'
import { SalesLogoutGuard } from '../features/car-wash/sales/ui/SalesLogoutGuard'

/**
 * Bao cả khung rửa xe và khung phòng trọ của người bán được hàng. Đơn đang nhập sống qua mọi trang, để đi M10, M11 hay
 * sang phòng trọ rồi quay lại vẫn còn (F09, mục 3.3); đăng xuất ở khung nào cũng biết đơn đang nhập và đơn chờ đồng bộ
 * (N28, mục 4.10).
 */
export function CarWashShell() {
  return (
    <DraftOrderProvider>
      <SalesLogoutGuard>
        <OfflineSyncRunner />
        <Outlet />
      </SalesLogoutGuard>
    </DraftOrderProvider>
  )
}
