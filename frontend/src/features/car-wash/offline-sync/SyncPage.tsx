import { useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router'
import { BreadcrumbHeading } from '../../../shared/BreadcrumbHeading'
import { useSession } from '../../auth/session'
import { canManageCarWash } from '../../auth/userRole'
import { ordersPath } from '../sales/salesPaths'
import { DeviceOrdersTab } from './DeviceOrdersTab'
import { pendingOrderCountQueryKey, offlineSyncApi } from './offlineSyncApi'
import { pendingTab } from './offlineSyncPaths'
import { PendingOrdersTab } from './PendingOrdersTab'
import { useOfflineOrders } from './useOfflineOrders'
import './offlineSync.css'

type SyncTab = 'DEVICE' | typeof pendingTab

/** M25: đơn trên máy chưa lên máy chủ (cả hai vai trò) và đơn chờ xử lý (chỉ chủ tiệm). */
export function SyncPage() {
  const { user } = useSession()
  const [searchParams, setSearchParams] = useSearchParams()
  const tab: SyncTab = searchParams.get('tab') === pendingTab ? pendingTab : 'DEVICE'
  const setTab = (next: SyncTab) => {
    setSearchParams(next === pendingTab ? { tab: pendingTab } : {}, { replace: true })
  }
  const isOwner = canManageCarWash(user.role)

  return (
    <div className="sync-page">
      {/* Mở từ Đơn hàng (nút Chờ đồng bộ): có đường quay lại như các trang khác (C19) */}
      <BreadcrumbHeading to={ordersPath} parentLabel="Đơn hàng" title="Chờ đồng bộ" />
      {isOwner && (
        <div className="filter-buttons filter-segments" role="group" aria-label="Loại đơn chờ">
          <button
            type="button"
            className="filter-button"
            aria-pressed={tab === 'DEVICE'}
            onClick={() => {
              setTab('DEVICE')
            }}
          >
            <DeviceTabLabel />
          </button>
          <button
            type="button"
            className="filter-button"
            aria-pressed={tab === 'PENDING'}
            onClick={() => {
              setTab('PENDING')
            }}
          >
            <PendingTabLabel />
          </button>
        </div>
      )}
      {tab === 'DEVICE' || !isOwner ? <DeviceOrdersTab /> : <PendingOrdersTab />}
    </div>
  )
}

function DeviceTabLabel() {
  const count = useOfflineOrders().data?.length ?? 0
  return <>Trên máy này ({count})</>
}

function PendingTabLabel() {
  const countQuery = useQuery({
    queryKey: pendingOrderCountQueryKey,
    queryFn: ({ signal }) => offlineSyncApi.pendingOrderCount(signal),
  })
  return countQuery.data === undefined ? <>Chờ xử lý</> : <>Chờ xử lý ({countQuery.data})</>
}
