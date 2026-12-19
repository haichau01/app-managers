import { useQuery } from '@tanstack/react-query'
import { Link, useParams } from 'react-router'
import { formatDateTime } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { PageHeading } from '../../../shared/PageHeading'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { newOrderPath, ordersPath } from '../sales/salesPaths'
import { CheckIcon, PlusIcon } from '../sales/ui/salesIcons'
import { customerLabelOf, type OfflineOrder } from './offlineOrder'
import { offlineOrderStore } from './offlineOrderStore'
import { syncPath } from './offlineSyncPaths'
import { offlineOrdersQueryKey } from './useOfflineOrders'
import '../sales/ui/sales.css'

/** M07 của đơn ngoại tuyến: "Đã lưu trên máy, chờ đồng bộ" và mã tạm thay mã HD. */
export function OfflineSavedPage() {
  const paymentAttemptId = useParams().paymentAttemptId ?? ''
  const orderQuery = useQuery({
    queryKey: [...offlineOrdersQueryKey, paymentAttemptId],
    queryFn: () => offlineOrderStore.get(paymentAttemptId),
  })

  return (
    <ScreenStateView
      state={queryScreenState(orderQuery)}
      emptyMessage=""
      onRetry={() => {
        void orderQuery.refetch()
      }}
    >
      {(order) => (order === null ? <AlreadySynced /> : <OfflineSaved order={order} />)}
    </ScreenStateView>
  )
}

function AlreadySynced() {
  return (
    <div className="screen-state">
      <p>Đơn này đã đồng bộ lên máy chủ.</p>
      <Link className="button" to={ordersPath}>
        Xem danh sách đơn
      </Link>
    </div>
  )
}

function OfflineSaved({ order }: { order: OfflineOrder }) {
  return (
    <div className="payment-success">
      <span className="payment-success-mark" aria-hidden="true">
        <CheckIcon />
      </span>
      <PageHeading title="Đã lưu trên máy, chờ đồng bộ" className="payment-success-title" />
      <p>
        <strong>{order.temporaryCode}</strong> · {formatDateTime(order.soldAt)}
      </p>
      <p>{customerLabelOf(order)}</p>
      <dl className="cart-totals">
        <div>
          <dt>Khách phải trả</dt>
          <dd className="amount">{formatMoney(order.checkout.expectedAmountDue)}</dd>
        </div>
        <div>
          <dt>Hình thức</dt>
          <dd>{order.paymentMethodNames.join(', ') || 'Không thu tiền'}</dd>
        </div>
      </dl>
      {/* Tiền thối chữ lớn như M07; khi mất mạng luôn thu đủ nên phần dư chỉ là tiền thối */}
      <div className="payment-success-change">
        <span>Tiền thối</span>
        <strong className="amount">{formatMoney(changeAmountOf(order))}</strong>
      </div>
      <p className="note">Có mạng lại thì app tự gửi lên máy chủ. Đừng xoá app khi còn đơn chờ.</p>
      <div className="payment-success-actions">
        <Link className="button-primary button-create-order" to={newOrderPath}>
          <PlusIcon />
          Tạo đơn mới
        </Link>
        <div className="payment-success-links">
          <Link className="button" to={syncPath}>
            Xem đơn chờ đồng bộ
          </Link>
          <Link className="button" to="/">
            Về Tổng quan
          </Link>
        </div>
      </div>
    </div>
  )
}

function changeAmountOf(order: OfflineOrder): bigint {
  const paid = order.checkout.payments.reduce(
    (total, payment) => total + BigInt(payment.amount),
    0n,
  )
  return paid - BigInt(order.checkout.expectedAmountDue)
}
