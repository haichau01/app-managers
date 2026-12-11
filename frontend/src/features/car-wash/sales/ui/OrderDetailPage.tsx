import { useState, type ReactNode } from 'react'
import { Link, useParams } from 'react-router'
import { useSession } from '../../../auth/session'
import { canManageCarWash } from '../../../auth/userRole'
import { BreadcrumbHeading } from '../../../../shared/BreadcrumbHeading'
import { formatDateTime } from '../../../../shared/format/dateTime'
import { formatDecimal, formatMoney } from '../../../../shared/format/money'
import { OfflineSaveNote } from '../../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../../shared/network/useOnlineStatus'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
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
import { useOpenDraft } from './useOpenDraft'
import './orders.css'

/** M09: tra cứu và huỷ đơn (F23, F24). Máy chủ chặn thu ngân xem đơn ngoài hôm nay (bảng 2.2). */
export function OrderDetailPage() {
  const orderId = Number(useParams().orderId)
  const orderQuery = useOrder(orderId)
  // M22 thu nợ xong thì về đây kèm câu báo
  const [notice] = useNoticeFromPreviousPage()

  return (
    <div className="order-detail-page">
      {orderQuery.data === undefined && (
        <BreadcrumbHeading to={ordersPath} parentLabel="Đơn hàng" />
      )}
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
  const [cancelMode, setCancelMode] = useState<CancelMode | null>(null)

  return (
    <>
      <BreadcrumbHeading
        to={ordersPath}
        parentLabel="Đơn hàng"
        title={order.invoiceCode ?? order.orderCode}
      />
      <StatusBanner order={order} />
      <div className="order-detail-columns">
        <div className="order-detail-column">
          <CustomerSection order={order} />
          <LinesSection order={order} />
        </div>
        <div className="order-detail-column">
          <TotalsSection order={order} />
          <div className="order-detail-scroll">
            <PaymentsSection order={order} />
            {isOwner && order.status !== 'DRAFT' && <FundEntriesSection orderId={order.id} />}
            <HistorySection order={order} />
          </div>
          {/* Nút luôn thấy ở cuối màn, không phải cuộn xuống (như giỏ hàng M03) */}
          <div className="order-detail-actions">
            <DebtCollectionLink order={order} />
            <OrderActions order={order} isOwner={isOwner} onCancel={setCancelMode} />
          </div>
        </div>
      </div>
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

/** Đã huỷ: dải đỏ trên cùng, không còn nút (M09). Đơn lưu tạm, hoá đơn: chữ kèm nền, không chỉ dựa vào màu (8.1). */
function StatusBanner({ order }: { order: OrderDetail }) {
  switch (order.status) {
    case 'CANCELLED':
      return (
        <div className="order-status order-status-cancelled" role="status">
          <strong>Đã huỷ</strong>
          {order.cancelReason && <span> · Lý do: {order.cancelReason}</span>}
        </div>
      )
    case 'DRAFT':
      return (
        <div className="order-status" role="status">
          {/* Tiêu đề đã là mã DH, không ghi lại */}
          <strong>Đang chờ thanh toán</strong>
        </div>
      )
    case 'COMPLETED':
      return (
        <div className="order-status order-status-completed" role="status">
          {/* Tiêu đề là mã HD; ghi rõ mã DH là đơn gốc để không tưởng là hai đơn */}
          <strong>Đã thanh toán</strong> · từ đơn {order.orderCode}
        </div>
      )
  }
}

/** Nhãn bên trái, giá trị bên phải như các trang chi tiết khác (M11, M21). */
function CustomerSection({ order }: { order: OrderDetail }) {
  const isWalkIn = !order.licensePlate && !order.customerName && !order.customerPhone
  return (
    <section className="order-section" aria-label="Khách">
      <h2 className="order-section-title">Khách</h2>
      <dl className="order-facts fact-rows">
        {isWalkIn && <Fact label="Khách">Khách lẻ</Fact>}
        {order.customerName && <Fact label="Tên khách">{order.customerName}</Fact>}
        {order.licensePlate && <Fact label="Biển số">{order.licensePlate}</Fact>}
        {order.customerPhone && <Fact label="Số điện thoại">{order.customerPhone}</Fact>}
      </dl>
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
    <section className="order-section" aria-label="Dòng hàng">
      <h2 className="order-section-title">Dòng hàng</h2>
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
    </section>
  )
}

/** Số liệu như ví dụ 6.2: tổng thành tiền, giảm cả đơn, khách phải trả, tiền khách đưa và tiền thối. */
function TotalsSection({ order }: { order: OrderDetail }) {
  const orderDiscount = orderDiscountOf(order)
  return (
    <section className="order-section" aria-label="Tổng tiền">
      <dl className="cart-totals">
        <div>
          <dt>Tổng thành tiền</dt>
          <dd className="amount">{formatMoney(order.totalLineAmount)}</dd>
        </div>
        {order.orderDiscountAmount > 0 && (
          <div>
            <dt>Giảm giá cả đơn {orderDiscountLabel(orderDiscount)}</dt>
            <dd className="amount">{formatMoney(order.orderDiscountAmount)}</dd>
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
    </section>
  )
}

function PaymentsSection({ order }: { order: OrderDetail }) {
  if (order.payments.length === 0 && order.debtAmount === 0) {
    return null
  }
  return (
    <section className="order-section" aria-label="Khoản thanh toán">
      <h2 className="order-section-title">Khoản thanh toán</h2>
      <dl className="cart-totals">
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
    <section className="order-section" aria-label="Phiếu quỹ">
      <h2 className="order-section-title">Phiếu quỹ</h2>
      <ScreenStateView
        state={queryScreenState(entriesQuery, (entries) => entries.length === 0)}
        emptyMessage="Không có phiếu quỹ"
        onRetry={() => {
          void entriesQuery.refetch()
        }}
      >
        {(entries) => (
          <ul className="order-lines">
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
    <section className="order-section" aria-label="Lịch sử">
      <h2 className="order-section-title">Lịch sử</h2>
      <dl className="order-facts fact-rows">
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
