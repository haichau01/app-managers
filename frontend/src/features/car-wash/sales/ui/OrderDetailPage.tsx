import { DeleteCarWashItem } from '../../trash/DeleteCarWashItem'
import { useState, type ReactNode } from 'react'
import { Link, useParams } from 'react-router'
import { useSession } from '../../../auth/session'
import { canDeleteUsedItems, canManageCarWash } from '../../../auth/userRole'
import { errorMessageOf } from '../../../../shared/api/errorMessages'
import { ConfirmPanel } from '../../../../shared/ConfirmPanel'
import { formatDateTime } from '../../../../shared/format/dateTime'
import { formatDecimal, formatMoney } from '../../../../shared/format/money'
import { OfflineSaveNote } from '../../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../../shared/network/useOnlineStatus'
import { PageHeader } from '../../../../shared/PageHeader'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import { useIsDesktop } from '../../../../shared/useIsDesktop'
import { useNoticeFromPreviousPage } from '../../../../shared/useNoticeFromPreviousPage'
import { fundEntryDetailPath } from '../../cashbook/cashbookPaths'
import { collectDebtPath } from '../../customers/customersPaths'
import { lineDiscountOf, orderDiscountOf } from '../domain/draftOrder'
import type { OrderDetail, OrderFundEntry } from '../salesApi'
import { orderDetailPath, ordersPath } from '../salesPaths'
import { CancelOrderSheet, type CancelMode } from './CancelOrderSheet'
import { lineDiscountLabel, orderDiscountLabel } from './discountLabels'
import { useOrder, useOrderFundEntries } from './salesQueries'
import { OpenDraftPrompt } from './OpenDraftPrompt'
import { receiptOfOrder } from './receipt'
import { ReceiptSheet } from './ReceiptSheet'
import { useDuplicateOrder } from './useDuplicateOrder'
import { useOpenDraft } from './useOpenDraft'
import './orders.css'
import './sales.css'

const backToOrders = { to: ordersPath, label: 'Đơn hàng' }

/** M09: tra cứu và huỷ đơn (F23, F24). Máy chủ chặn thu ngân xem đơn ngoài hôm nay (bảng 2.2). */
export function OrderDetailPage() {
  const orderId = Number(useParams().orderId)
  const orderQuery = useOrder(orderId)
  // M22 thu nợ xong thì về đây kèm câu báo
  const [notice] = useNoticeFromPreviousPage()

  return (
    <div className="order-detail-page">
      {orderQuery.data === undefined && <PageHeader back={backToOrders} />}
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(orderQuery)}
        emptyMessage=""
        onRetry={() => {
          void orderQuery.refetch()
        }}
      >
        {(order) => <OrderDetailView order={order} />}
      </ScreenStateView>
    </div>
  )
}

function OrderDetailView({ order }: { order: OrderDetail }) {
  const { user } = useSession()
  const isOwner = canManageCarWash(user.role)
  const isDesktop = useIsDesktop()
  const [cancelMode, setCancelMode] = useState<CancelMode | null>(null)
  const buttons = (
    <div className="order-detail-actions">
      <DebtCollectionLink order={order} />
      <CopyActions order={order} />
      <OrderActions order={order} isOwner={isOwner} onCancel={setCancelMode} />
    </div>
  )

  return (
    <>
      <PageHeader
        title={order.invoiceCode ?? order.orderCode}
        back={backToOrders}
        note={order.invoiceCode === null ? undefined : `Từ đơn ${order.orderCode}`}
        actions={
          <>
            <OrderStatusChip order={order} />
            {isDesktop && buttons}
          </>
        }
      />
      <CancelledBanner order={order} />
      <div className="order-detail-columns">
        <div className="order-detail-column">
          <CustomerSection order={order} />
          <LinesSection order={order} />
        </div>
        <div className="order-detail-column">
          <PaymentsSection order={order} />
          {isOwner && order.status !== 'DRAFT' && <FundEntriesSection orderId={order.id} />}
          <HistorySection order={order} />
        </div>
      </div>
      {/* Điện thoại: nút huỷ ở cuối nội dung, không dính đáy, để không bấm nhầm (P09); máy tính ở đầu trang */}
      {!isDesktop && buttons}
      {canDeleteUsedItems(user.role) && (
        <DeleteCarWashItem
          kind={order.invoiceCode === null ? 'DRAFT_ORDER' : 'INVOICE'}
          entityId={order.id}
          label={order.invoiceCode === null ? 'Xoá đơn' : 'Xoá hoá đơn'}
          name={order.invoiceCode ?? order.orderCode}
          className="button button-danger order-delete"
          nextPath={ordersPath}
        />
      )}
      {cancelMode !== null && (
        <CancelOrderSheet
          order={order}
          mode={cancelMode}
          onClose={() => {
            setCancelMode(null)
          }}
        />
      )}
    </>
  )
}

/** Trạng thái ở đầu trang: chữ kèm nền, không chỉ dựa vào màu (8.1). */
function OrderStatusChip({ order }: { order: OrderDetail }) {
  if (order.status === 'CANCELLED') {
    return <span className="status-chip status-chip-danger">Đã huỷ</span>
  }
  if (order.status === 'DRAFT') {
    return <span className="status-chip status-chip-warning">Đang chờ</span>
  }
  if (order.remainingDebt > 0) {
    return <span className="status-chip status-chip-danger">Chưa thu đủ</span>
  }
  return <span className="status-chip status-chip-success">Đã thu đủ</span>
}

/** Đã huỷ: dải đỏ trên cùng kèm lý do, không còn nút (M09). */
function CancelledBanner({ order }: { order: OrderDetail }) {
  if (order.status !== 'CANCELLED') {
    return null
  }
  return (
    <div className="order-status-cancelled" role="status">
      <strong>Đã huỷ</strong>
      {order.cancelReason && <span> · Lý do: {order.cancelReason}</span>}
    </div>
  )
}

/** Biển số đậm, khách và số điện thoại dưới; bên phải là lúc thu (hoặc lúc tạo) và người làm (P09). */
function CustomerSection({ order }: { order: OrderDetail }) {
  const customerName = order.customerName ?? 'Khách lẻ'
  const main = order.licensePlate ?? customerName
  const details = [order.licensePlate === null ? null : customerName, order.customerPhone]
    .filter((part) => part !== null)
    .join(' · ')
  const actorName = order.completedAt === null ? order.createdByName : order.collectedByName
  return (
    <section className="order-customer" aria-label="Khách">
      <div className="order-customer-text">
        <strong>{main}</strong>
        {details !== '' && <span className="note">{details}</span>}
      </div>
      <div className="order-customer-time note">
        <span>{formatDateTime(order.completedAt ?? order.createdAt)}</span>
        {actorName && (
          <span>
            {order.completedAt === null ? 'Tạo' : 'Thu'}: {actorName}
          </span>
        )}
      </div>
    </section>
  )
}

function Fact({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div>
      <dt>{label}</dt>
      <dd>{children}</dd>
    </div>
  )
}

function LinesSection({ order }: { order: OrderDetail }) {
  return (
    <section aria-label="Hàng hoá">
      <h2 className="section-label">Hàng hoá</h2>
      <div className="order-card">
        <ul className="order-lines">
          {order.lines.map((line) => {
            const discount = lineDiscountOf(line)
            return (
              <li key={line.id} className="order-line">
                <span className="order-line-name">{line.productName}</span>
                <span className="amount">{formatMoney(line.lineAmount)}</span>
                <span className="note">
                  {formatDecimal(line.quantity)}
                  {line.unit && ` ${line.unit}`} × {formatMoney(line.discountedPrice)}
                  {discount !== null &&
                    ` (giá ${formatMoney(line.unitPrice)}, giảm ${lineDiscountLabel(discount)})`}
                </span>
                {line.note && <span className="note">{line.note}</span>}
              </li>
            )
          })}
        </ul>
        <OrderTotals order={order} />
      </div>
    </section>
  )
}

/** Số liệu như ví dụ 6.2: tổng thành tiền, giảm cả đơn, khách phải trả, tiền khách đưa và tiền thối. */
function OrderTotals({ order }: { order: OrderDetail }) {
  const orderDiscount = orderDiscountOf(order)
  return (
    <dl className="cart-totals order-totals">
      <div>
        <dt>Tổng thành tiền</dt>
        <dd className="amount">{formatMoney(order.totalLineAmount)}</dd>
      </div>
      {order.orderDiscountAmount > 0 && (
        <div>
          <dt>Giảm giá cả đơn {orderDiscountLabel(orderDiscount)}</dt>
          <dd className="amount cart-discount-amount">−{formatMoney(order.orderDiscountAmount)}</dd>
        </div>
      )}
      <div className="cart-amount-due">
        <dt>Khách phải trả</dt>
        <dd className="amount">{formatMoney(order.amountDue)}</dd>
      </div>
      {order.cashReceived > 0 && (
        <>
          <div>
            <dt>Khách đưa tiền mặt</dt>
            <dd className="amount">{formatMoney(order.cashReceived)}</dd>
          </div>
          <div>
            <dt>Tiền thối</dt>
            <dd className="amount">{formatMoney(order.changeAmount)}</dd>
          </div>
        </>
      )}
    </dl>
  )
}

function PaymentsSection({ order }: { order: OrderDetail }) {
  if (order.payments.length === 0 && order.debtAmount === 0) {
    return null
  }
  return (
    <section aria-label="Khoản thanh toán">
      <h2 className="section-label">Khoản thanh toán</h2>
      <dl className="cart-totals order-card order-payments">
        {order.payments.map((payment) => (
          <div key={payment.id}>
            <dt>
              {payment.paymentMethodName} <span className="note">vào {payment.fundName}</span>
            </dt>
            <dd className="amount">{formatMoney(payment.amount)}</dd>
          </div>
        ))}
        {order.debtAmount > 0 && (
          <div>
            <dt>Ghi nợ{order.customerName && ` (${order.customerName})`}</dt>
            <dd className="amount">{formatMoney(order.debtAmount)}</dd>
          </div>
        )}
        {order.remainingDebt > 0 && (
          <div>
            <dt className="danger-amount">Còn nợ</dt>
            <dd className="amount danger-amount">{formatMoney(order.remainingDebt)}</dd>
          </div>
        )}
      </dl>
    </section>
  )
}

/** Phiếu thu, phiếu chi của đơn: chỉ chủ tiệm (mục 2.2). */
function FundEntriesSection({ orderId }: { orderId: number }) {
  const entriesQuery = useOrderFundEntries(orderId, true)
  return (
    <section aria-label="Phiếu quỹ">
      <h2 className="section-label">Phiếu quỹ</h2>
      <ScreenStateView
        state={queryScreenState(entriesQuery, (entries) => entries.length === 0)}
        emptyMessage="Không có phiếu quỹ"
        onRetry={() => {
          void entriesQuery.refetch()
        }}
      >
        {(entries) => (
          <ul className="order-lines order-card">
            {entries.map((entry) => (
              <FundEntryRow key={entry.id} entry={entry} />
            ))}
          </ul>
        )}
      </ScreenStateView>
    </section>
  )
}

function FundEntryRow({ entry }: { entry: OrderFundEntry }) {
  const sign = entry.direction === 'IN' ? '+' : '−'
  return (
    <li>
      <Link className="order-line order-fund-entry" to={fundEntryDetailPath(entry.id)}>
        <span className="order-line-name">
          {entry.code} · {entry.kind === 'SALE' ? 'Thu bán hàng' : 'Chi hoàn tiền'}
        </span>
        <span className={`amount fund-entry-${entry.direction.toLowerCase()}`}>
          {sign}
          {formatMoney(entry.amount)}
        </span>
        <span className="note">
          {entry.fundName} · {formatDateTime(entry.occurredAt)}
          {entry.status === 'CANCELLED' && ' · Đã huỷ'}
        </span>
      </Link>
    </li>
  )
}

function HistorySection({ order }: { order: OrderDetail }) {
  return (
    <section aria-label="Lịch sử">
      <h2 className="section-label">Lịch sử</h2>
      <dl className="order-facts order-card">
        <Fact label="Tạo lúc">
          {formatDateTime(order.createdAt)}, {order.createdByName}
        </Fact>
        {order.completedAt && (
          <Fact label="Thu tiền lúc">
            {formatDateTime(order.completedAt)}
            {order.collectedByName && `, ${order.collectedByName}`}
          </Fact>
        )}
        {order.cancelledAt && (
          <Fact label="Huỷ lúc">
            {formatDateTime(order.cancelledAt)}
            {order.cancelledByName && `, ${order.cancelledByName}`}
          </Fact>
        )}
        {order.recreatedFromOrderId !== null && (
          <Fact label="Tạo lại từ">
            <Link to={orderDetailPath(order.recreatedFromOrderId)}>Đơn đã huỷ</Link>
          </Fact>
        )}
      </dl>
    </section>
  )
}

/** Xem trước hoá đơn để gửi khách, và nhân đôi thành đơn mới; đơn nào cũng làm được, không đổi gì ở đơn này. */
function CopyActions({ order }: { order: OrderDetail }) {
  const [isPreviewing, setIsPreviewing] = useState(false)
  const duplicate = useDuplicateOrder(order)
  // Nhân đôi cần giá đang bán từ máy chủ
  const isOnline = useOnlineStatus()

  return (
    <div className="order-actions">
      <button
        type="button"
        className="button"
        onClick={() => {
          setIsPreviewing(true)
        }}
      >
        Xem trước
      </button>
      {duplicate.isConfirming ? (
        <ConfirmPanel
          label="Nhân đôi đơn"
          question="Máy đang có đơn khác chưa xong. Nhân đôi thì đơn trên máy sẽ được thay."
        >
          <div className="confirm-actions">
            <button type="button" className="button" onClick={duplicate.cancel}>
              Ở lại
            </button>
            <button type="button" className="button" onClick={duplicate.confirm}>
              Thay bằng đơn nhân đôi
            </button>
          </div>
        </ConfirmPanel>
      ) : (
        <button
          type="button"
          className="button"
          disabled={!isOnline || duplicate.isPending}
          onClick={duplicate.request}
        >
          Nhân đôi đơn
        </button>
      )}
      {duplicate.error && (
        <p className="form-error" role="alert">
          {errorMessageOf(duplicate.error)}
        </p>
      )}
      {isPreviewing && (
        <ReceiptSheet
          receipt={receiptOfOrder(order)}
          onClose={() => {
            setIsPreviewing(false)
          }}
        />
      )}
    </div>
  )
}

interface OrderActionsProps {
  order: OrderDetail
  isOwner: boolean
  onCancel: (mode: CancelMode) => void
}

/** Đơn lưu tạm: mở vào giỏ hoặc huỷ. Hoá đơn: chỉ chủ tiệm huỷ, Huỷ và tạo lại (bảng 2.2, 4.4). Đã huỷ: không nút. */
function OrderActions({ order, isOwner, onCancel }: OrderActionsProps) {
  const openDraft = useOpenDraft()
  // Huỷ đơn, huỷ và tạo lại cần máy chủ (bảng 4.10)
  const isOnline = useOnlineStatus()
  if (order.status === 'DRAFT') {
    return (
      <div className="order-actions">
        <OpenDraftPrompt openDraft={openDraft} />
        <button
          type="button"
          className="button-primary"
          disabled={openDraft.isPending}
          onClick={() => {
            openDraft.request(order.id)
          }}
        >
          Mở đơn để sửa, thu tiền
        </button>
        <button
          type="button"
          className="button button-danger"
          disabled={!isOnline}
          onClick={() => {
            onCancel('CANCEL_DRAFT')
          }}
        >
          Huỷ đơn
        </button>
        <OfflineSaveNote isOnline={isOnline} />
      </div>
    )
  }
  if (order.status === 'COMPLETED' && isOwner) {
    return (
      <div className="order-actions">
        <button
          type="button"
          className="button"
          disabled={!isOnline}
          onClick={() => {
            onCancel('CANCEL_AND_RECREATE')
          }}
        >
          Huỷ và tạo lại
        </button>
        <button
          type="button"
          className="button button-danger"
          disabled={!isOnline}
          onClick={() => {
            onCancel('CANCEL_INVOICE')
          }}
        >
          Huỷ đơn
        </button>
        <OfflineSaveNote isOnline={isOnline} />
      </div>
    )
  }
  return null
}

/** M09: Thu nợ khi hoá đơn còn nợ, cả hai vai trò. */
function DebtCollectionLink({ order }: { order: OrderDetail }) {
  if (order.remainingDebt === 0 || order.customerId === null) {
    return null
  }
  return (
    <Link className="button-primary full-width" to={collectDebtPath(order.customerId, order.id)}>
      Thu nợ
    </Link>
  )
}
