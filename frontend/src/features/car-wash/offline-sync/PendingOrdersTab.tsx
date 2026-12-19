import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { formatDateTime } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { DiscardPendingSheet } from './DiscardPendingSheet'
import { isOverdue } from './offlineOrder'
import { OfflineOrderLines } from './OfflineOrderLines'
import {
  offlineSyncApi,
  pendingOrdersQueryKey,
  type OfflineCheckoutRequest,
  type PendingOrderSummary,
} from './offlineSyncApi'
import { RecordPendingSheet } from './RecordPendingSheet'

/** Đơn chờ xử lý kèm nguyên văn đơn điện thoại gửi (9.3), đã đọc ra. */
export interface PendingOrderView {
  readonly summary: PendingOrderSummary
  readonly original: OfflineCheckoutRequest
}

type OpenSheet =
  | { readonly kind: 'none' }
  | { readonly kind: 'record'; readonly order: PendingOrderView }
  | { readonly kind: 'discard'; readonly order: PendingOrderView }

/** Tab Chờ xử lý (M25, chỉ chủ tiệm): đơn bị vướng khi đồng bộ, chưa vào doanh thu (mục 4.10, quy tắc 5, 6). */
export function PendingOrdersTab() {
  const [sheet, setSheet] = useState<OpenSheet>({ kind: 'none' })
  const pendingQuery = useQuery({
    queryKey: pendingOrdersQueryKey,
    queryFn: ({ signal }) => offlineSyncApi.pendingOrders(signal),
    // Máy chủ chỉ nhận đơn đã qua kiểm tra dạng, nên nguyên văn luôn đọc được
    select: (orders) =>
      orders.map((summary) => ({
        summary,
        original: JSON.parse(summary.payload) as OfflineCheckoutRequest,
      })),
  })
  const close = () => {
    setSheet({ kind: 'none' })
  }

  return (
    <>
      <ScreenStateView
        state={queryScreenState(pendingQuery, (orders) => orders.length === 0)}
        emptyMessage="Không có đơn chờ xử lý ✓"
        onRetry={() => {
          void pendingQuery.refetch()
        }}
      >
        {(orders) => (
          <>
            <p className="sync-summary">
              {orders.length} đơn · thực giữ{' '}
              <span className="amount">
                {formatMoney(
                  orders.reduce((sum, order) => sum + BigInt(order.summary.amountKept), 0n),
                )}
              </span>
            </p>
            <ul className="card-rows">
              {orders.map((order) => (
                <li key={order.summary.id} className="sync-item">
                  <PendingOrderSummaryView order={order} />
                  <div className="sync-item-actions">
                    <button
                      type="button"
                      className="button"
                      onClick={() => {
                        setSheet({ kind: 'record', order })
                      }}
                    >
                      Ghi thành hoá đơn
                    </button>
                    <button
                      type="button"
                      className="button button-danger"
                      onClick={() => {
                        setSheet({ kind: 'discard', order })
                      }}
                    >
                      Bỏ
                    </button>
                  </div>
                </li>
              ))}
            </ul>
          </>
        )}
      </ScreenStateView>
      {sheet.kind === 'record' && <RecordPendingSheet order={sheet.order} onClose={close} />}
      {sheet.kind === 'discard' && <DiscardPendingSheet order={sheet.order} onClose={close} />}
    </>
  )
}

function PendingOrderSummaryView({ order }: { order: PendingOrderView }) {
  const { summary, original } = order
  const isLate = isOverdue(summary.createdAt, new Date())
  const customer = [original.checkout.order.licensePlate, original.checkout.order.customerName]
    .filter(Boolean)
    .join(' · ')
  const seller =
    summary.senderName === summary.sellerName
      ? summary.sellerName
      : `${summary.sellerName} (chủ tiệm ${summary.senderName} gửi hộ)`
  return (
    <div className="sync-item-content">
      <span className="sync-item-code">{summary.temporaryCode}</span>
      <span className="amount">{formatMoney(summary.amountKept)}</span>
      <span className="note">
        Bán lúc {formatDateTime(original.soldAt)} · {customer === '' ? 'Khách lẻ' : customer}
      </span>
      <span className="note">
        Người bán: {seller} · Máy {summary.deviceCode}
      </span>
      <span className={isLate ? 'note danger-amount' : 'note'}>
        Lên máy chủ lúc {formatDateTime(summary.createdAt)}
        {isLate && ' · Chờ quá 24 giờ'}
      </span>
      <span className="form-error">Lý do: {summary.blockReason}</span>
      <span className="note">
        Thực giữ {formatMoney(summary.amountKept)} · Máy chủ tính{' '}
        {formatMoney(summary.serverAmountDue)}
      </span>
      <OfflineOrderLines order={original.checkout.order} />
    </div>
  )
}
