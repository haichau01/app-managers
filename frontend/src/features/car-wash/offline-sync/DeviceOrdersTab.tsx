import { useState } from 'react'
import type { CurrentUser } from '../../auth/authApi'
import { useSession } from '../../auth/session'
import { canManageCarWash } from '../../auth/userRole'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { formatDateTime } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { Sheet } from '../../../shared/sheet/Sheet'
import { customerLabelOf, isOverdue, type OfflineOrder } from './offlineOrder'
import { OfflineOrderLines } from './OfflineOrderLines'
import { sendOnBehalf, syncOfflineOrders } from './offlineSync'
import { offlineOrderStore } from './offlineOrderStore'
import {
  useHiddenOfflineOrderCount,
  useOfflineOrders,
  useRefreshOfflineOrders,
} from './useOfflineOrders'

const notSentMessage = 'Chưa gửi được lên máy chủ. Kiểm tra kết nối rồi thử lại.'

/** Tab Trên máy này (M25): đơn đã thu trên máy, chưa lên máy chủ; nút Đồng bộ ngay và Gửi hộ. */
export function DeviceOrdersTab() {
  const ordersQuery = useOfflineOrders()
  const hiddenCount = useHiddenOfflineOrderCount()
  return (
    <>
      {hiddenCount > 0 && (
        <p className="sync-warning">
          Còn {hiddenCount} đơn của người khác trên máy. Nhờ chủ tiệm đăng nhập trên máy này để gửi
          hộ.
        </p>
      )}
      <ScreenStateView
        state={queryScreenState(ordersQuery, (orders) => orders.length === 0)}
        emptyMessage="Mọi đơn đã đồng bộ ✓"
        onRetry={() => {
          void ordersQuery.refetch()
        }}
      >
        {(orders) => <DeviceOrders orders={orders} />}
      </ScreenStateView>
    </>
  )
}

function DeviceOrders({ orders }: { orders: readonly OfflineOrder[] }) {
  const { user } = useSession()
  const refresh = useRefreshOfflineOrders()
  const [isSyncing, setIsSyncing] = useState(false)
  const [notice, setNotice] = useState('')
  const [removing, setRemoving] = useState<OfflineOrder | null>(null)
  const total = orders.reduce((sum, order) => sum + BigInt(order.checkout.expectedAmountDue), 0n)

  async function run(work: () => Promise<void>) {
    setIsSyncing(true)
    setNotice('')
    try {
      await work()
    } catch (error) {
      setNotice(errorMessageOf(error))
    } finally {
      await refresh()
      setIsSyncing(false)
    }
  }

  async function syncNow() {
    await syncOfflineOrders(user.userId)
    const left = await offlineOrderStore.list()
    if (left.some((order) => order.sellerId === user.userId && order.lastError === null)) {
      setNotice(notSentMessage)
    }
  }

  async function sendForSeller(order: OfflineOrder) {
    if ((await sendOnBehalf(order)) === 'UNREACHABLE') {
      setNotice(notSentMessage)
    }
  }

  return (
    <>
      <p className="sync-summary">
        {orders.length} đơn · <span className="amount">{formatMoney(total)}</span>
      </p>
      <ul className="card-rows">
        {orders.map((order) => (
          <li key={order.paymentAttemptId} className="sync-item">
            <DeviceOrderSummary order={order} />
            {canSendOnBehalf(user, order) && (
              <button
                type="button"
                className="button"
                disabled={isSyncing}
                onClick={() => void run(() => sendForSeller(order))}
              >
                Gửi hộ
              </button>
            )}
            {order.kind === 'UNCONFIRMED_DEBT' && order.lastError !== null && (
              // Máy chủ đã trả lời rõ là không ghi đơn này (4.3), nên bỏ khỏi máy không mất hoá đơn nào
              <button
                type="button"
                className="button button-danger"
                disabled={isSyncing}
                onClick={() => {
                  setRemoving(order)
                }}
              >
                Bỏ khỏi máy
              </button>
            )}
          </li>
        ))}
      </ul>
      <p className="form-error" role="alert">
        {notice}
      </p>
      <button
        type="button"
        className="button-primary full-width sticky-action"
        disabled={isSyncing}
        onClick={() => void run(syncNow)}
      >
        {isSyncing ? 'Đang đồng bộ...' : 'Đồng bộ ngay'}
      </button>
      {removing !== null && (
        <RemoveFromDeviceSheet
          order={removing}
          onClose={() => {
            setRemoving(null)
          }}
          onConfirm={() => {
            setRemoving(null)
            void run(() => offlineOrderStore.remove(removing.paymentAttemptId))
          }}
        />
      )}
    </>
  )
}

function DeviceOrderSummary({ order }: { order: OfflineOrder }) {
  const isLate = isOverdue(order.soldAt, new Date())
  return (
    <div className="sync-item-content">
      <span className="sync-item-code">
        {order.kind === 'UNCONFIRMED_DEBT' ? 'Chờ xác nhận' : order.temporaryCode}
      </span>
      <span className="amount">{formatMoney(order.checkout.expectedAmountDue)}</span>
      <span className={isLate ? 'note danger-amount' : 'note'}>
        {formatDateTime(order.soldAt)}
        {isLate && ' · Chờ quá 24 giờ'} · {customerLabelOf(order)}
      </span>
      <span className="note">
        {order.paymentMethodNames.join(' + ') || 'Không thu tiền'} · Người bán: {order.sellerName}
      </span>
      {order.kind === 'UNCONFIRMED_DEBT' && (
        <span className="note">Đơn có ghi nợ đã gửi, chưa rõ kết quả. Đừng thu tiền lần nữa.</span>
      )}
      {order.lastError !== null && <span className="form-error">{order.lastError}</span>}
      <OfflineOrderLines order={order.checkout.order} />
    </div>
  )
}

// Đơn có ghi nợ chưa rõ kết quả đi lại bằng thanh toán thường của người bán, không gửi hộ vào đơn chờ (mục 4.10)
function canSendOnBehalf(user: CurrentUser, order: OfflineOrder): boolean {
  return (
    canManageCarWash(user.role) && order.sellerId !== user.userId && order.kind === 'OFFLINE_SALE'
  )
}

/** Mục 8.3: xoá luôn hỏi lại. Đơn bỏ khỏi máy không lấy lại được, khách còn mua thì phải nhập lại. */
function RemoveFromDeviceSheet({
  order,
  onClose,
  onConfirm,
}: {
  order: OfflineOrder
  onClose: () => void
  onConfirm: () => void
}) {
  return (
    <Sheet title={`Bỏ đơn ${order.temporaryCode ?? ''} khỏi máy`} onClose={onClose}>
      <p>
        Máy chủ chưa ghi đơn này. Bỏ khỏi máy thì không lấy lại được; khách vẫn mua thì nhập lại
        đơn.
      </p>
      <div className="sheet-actions">
        <button type="button" className="button" onClick={onClose}>
          Giữ lại
        </button>
        <button type="button" className="button button-danger" onClick={onConfirm}>
          Bỏ khỏi máy
        </button>
      </div>
    </Sheet>
  )
}
