import { Link, useParams } from 'react-router'
import { formatDateTime } from '../../../../shared/format/dateTime'
import { formatMoney } from '../../../../shared/format/money'
import { PageHeading } from '../../../../shared/PageHeading'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import type { OrderDetail } from '../salesApi'
import { newOrderPath, orderDetailPath } from '../salesPaths'
import { CheckIcon, PlusIcon } from './salesIcons'
import { useOrder } from './salesQueries'
import './sales.css'

/** M07: chỉ hiện sau khi máy chủ xác nhận đã lưu; số liệu lấy từ hoá đơn máy chủ trả về. */
export function PaymentSuccessPage() {
  const orderId = Number(useParams().orderId)
  const orderQuery = useOrder(orderId)

  return (
    <ScreenStateView
      state={queryScreenState(orderQuery)}
      emptyMessage=""
      onRetry={() => {
        void orderQuery.refetch()
      }}
    >
      {(order) => <PaymentSuccess order={order} />}
    </ScreenStateView>
  )
}

function PaymentSuccess({ order }: { order: OrderDetail }) {
  if (order.status !== 'COMPLETED' || order.completedAt === null) {
    return (
      <div className="screen-state">
        {/* Gửi lại thanh toán sau khi hoá đơn đã bị huỷ: máy chủ trả trạng thái hiện tại (4.3 bước 2) */}
        <p>
          {order.status === 'CANCELLED'
            ? `Hoá đơn ${order.invoiceCode ?? order.orderCode} đã bị huỷ.`
            : `Đơn ${order.orderCode} chưa được thu tiền.`}
        </p>
        <Link className="button" to={orderDetailPath(order.id)}>
          Xem đơn
        </Link>
      </div>
    )
  }

  const customer = [order.licensePlate, order.customerName].filter(Boolean).join(' · ')
  return (
    <div className="payment-success">
      <span className="payment-success-mark" aria-hidden="true">
        <CheckIcon />
      </span>
      <PageHeading title="Thanh toán thành công" className="payment-success-title" />
      <p>
        <strong>{order.invoiceCode}</strong> · {formatDateTime(order.completedAt)}
      </p>
      <p>{customer === '' ? 'Khách lẻ' : customer}</p>
      <dl className="cart-totals">
        <div>
          <dt>Khách phải trả</dt>
          <dd className="amount">{formatMoney(order.amountDue)}</dd>
        </div>
        {order.payments.map((payment) => (
          <div key={payment.id}>
            <dt>{payment.paymentMethodName}</dt>
            <dd className="amount">{formatMoney(payment.amount)}</dd>
          </div>
        ))}
        {order.remainingDebt > 0 && (
          <div>
            <dt className="danger-amount">
              Còn nợ{order.customerName && ` (${order.customerName})`}
            </dt>
            <dd className="amount danger-amount">{formatMoney(order.remainingDebt)}</dd>
          </div>
        )}
        {order.cashReceived > 0 && (
          <div>
            <dt>Khách đưa tiền mặt</dt>
            <dd className="amount">{formatMoney(order.cashReceived)}</dd>
          </div>
        )}
      </dl>
      {/* Tiền thối chữ lớn để thu ngân đọc nhanh khi trả tiền (M07) */}
      <div className="payment-success-change">
        <span>Tiền thối</span>
        <strong className="amount">{formatMoney(order.changeAmount)}</strong>
      </div>
      <div className="payment-success-actions">
        <Link className="button-primary button-create-order" to={newOrderPath}>
          <PlusIcon />
          Tạo đơn mới
        </Link>
        <div className="payment-success-links">
          <Link className="button" to={orderDetailPath(order.id)}>
            Xem hoá đơn
          </Link>
          <Link className="button" to="/">
            Về Tổng quan
          </Link>
        </div>
      </div>
    </div>
  )
}
