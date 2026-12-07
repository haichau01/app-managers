import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { useNavigate } from 'react-router'
import { ApiError } from '../../../../shared/api/ApiError'
import { errorMessageForCode, errorMessageOf } from '../../../../shared/api/errorMessages'
import { formatDate, vietnamDateOf } from '../../../../shared/format/dateTime'
import { formatMoney } from '../../../../shared/format/money'
import { showFieldErrorsInForm } from '../../../../shared/form/showFieldErrorsInForm'
import { Sheet } from '../../../../shared/sheet/Sheet'
import { useBalances } from '../../cashbook/useCashbook'
import { draftFromOrder } from '../domain/draftOrder'
import { salesApi, type OrderDetail } from '../salesApi'
import { cartPath } from '../salesPaths'
import { useRefreshSales } from './salesQueries'
import { useDraftOrder } from './useDraftOrder'

/** Ba cách huỷ ở M09 (4.4): đơn lưu tạm, hoá đơn, hoá đơn rồi mở đơn mới chép từ đơn cũ. */
export type CancelMode = 'CANCEL_DRAFT' | 'CANCEL_INVOICE' | 'CANCEL_AND_RECREATE'

// Hoá đơn: lý do 3–200 ký tự (M09, INVALID_CANCEL_REASON)
const minInvoiceReasonLength = 3
const maxReasonLength = 200

const titles: Record<CancelMode, string> = {
  CANCEL_DRAFT: 'Huỷ đơn lưu tạm',
  CANCEL_INVOICE: 'Huỷ hoá đơn',
  CANCEL_AND_RECREATE: 'Huỷ và tạo lại',
}

interface CancelOrderSheetProps {
  order: OrderDetail
  mode: CancelMode
  onClose: () => void
}

/** Bảng trượt huỷ đơn: lý do, số tiền hoàn theo từng quỹ, Xác nhận huỷ (M09). */
export function CancelOrderSheet({ order, mode, onClose }: CancelOrderSheetProps) {
  const [reason, setReason] = useState('')
  const [reasonError, setReasonError] = useState('')
  const cancel = useCancelOrder(order, mode, onClose)
  const isDraft = mode === 'CANCEL_DRAFT'
  // Đang gửi thì không đóng: đóng rồi máy chủ báo lỗi thì không ai thấy câu lỗi
  const closeUnlessSending = () => {
    if (!cancel.isPending) {
      onClose()
    }
  }

  return (
    <Sheet title={titles[mode]} onClose={closeUnlessSending}>
      <form
        className="form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          const trimmed = reason.trim()
          if (!isDraft && trimmed.length < minInvoiceReasonLength) {
            showFieldErrorsInForm(event.currentTarget, () => {
              setReasonError(errorMessageForCode('INVALID_CANCEL_REASON'))
            })
            return
          }
          setReasonError('')
          cancel.mutate(trimmed)
        }}
      >
        <p>{explanationOf(mode)}</p>
        {!isDraft && <RefundList order={order} />}
        {mode === 'CANCEL_AND_RECREATE' && <RecreateNotes order={order} />}
        <div className="field">
          <label className="field-label" htmlFor="cancel-reason">
            {isDraft ? 'Lý do (không bắt buộc)' : 'Lý do'}
            {!isDraft && (
              <span className="required-mark" aria-hidden="true">
                {' '}
                *
              </span>
            )}
          </label>
          <input
            id="cancel-reason"
            className="text-input"
            type="text"
            maxLength={maxReasonLength}
            value={reason}
            aria-required={!isDraft}
            aria-invalid={reasonError !== ''}
            aria-describedby={reasonError === '' ? undefined : 'cancel-reason-error'}
            onChange={(event) => {
              setReason(event.target.value)
            }}
          />
          {reasonError && (
            <p id="cancel-reason-error" className="field-error">
              {reasonError}
            </p>
          )}
        </div>
        {cancel.error && (
          <p className="form-error" role="alert">
            {errorMessageOf(cancel.error)}
          </p>
        )}
        <div className="sheet-actions">
          <button type="button" className="button" disabled={cancel.isPending} onClick={onClose}>
            Ở lại
          </button>
          <button type="submit" className="button button-danger" disabled={cancel.isPending}>
            {cancel.isPending ? 'Đang huỷ...' : 'Xác nhận huỷ'}
          </button>
        </div>
      </form>
    </Sheet>
  )
}

/**
 * Hoàn đúng số đã thu vào từng quỹ: tiền mặt hoàn số thực giữ, không gồm tiền thối (4.4), cộng tiền thu nợ đã trừ vào
 * hoá đơn ở quỹ đã nhận (6.5 quy tắc 5). Máy chủ tính lại khi huỷ; đây chỉ là số cộng để chủ tiệm xem trước.
 */
function RefundList({ order }: { order: OrderDetail }) {
  const today = vietnamDateOf(new Date())
  // Chỉ để cảnh báo quỹ âm (M09): không đọc được số dư thì không cảnh báo, vẫn cho huỷ
  const balancesQuery = useBalances(today, today)
  const refundByFund = new Map<number, { fundName: string; amount: number }>()
  for (const received of [...order.payments, ...order.debtCollections]) {
    const amount = (refundByFund.get(received.fundId)?.amount ?? 0) + received.amount
    refundByFund.set(received.fundId, { fundName: received.fundName, amount })
  }
  if (refundByFund.size === 0) {
    return <p className="note">Không có tiền hoàn.</p>
  }
  const closingByFund = new Map(
    (balancesQuery.data?.funds ?? []).map((item) => [item.fund.id, item.balance.closing]),
  )
  const fundsGoingNegative = [...refundByFund].filter(([fundId, { amount }]) => {
    const closing = closingByFund.get(fundId)
    return closing !== undefined && BigInt(closing) - BigInt(amount) < 0n
  })
  return (
    <>
      <dl className="cart-totals">
        {[...refundByFund].map(([fundId, { fundName, amount }]) => (
          <div key={fundId}>
            <dt>Hoàn từ {fundName}</dt>
            <dd className="amount">{formatMoney(amount)}</dd>
          </div>
        ))}
      </dl>
      {/* M09 trạng thái riêng: quỹ sẽ âm sau khi hoàn thì cảnh báo, vẫn cho xác nhận */}
      {fundsGoingNegative.map(([fundId, { fundName }]) => (
        <p key={fundId} className="checkout-warning" role="status">
          {fundName} đang còn {formatMoney(closingByFund.get(fundId) ?? 0)}. Sau khi hoàn quỹ sẽ âm.
        </p>
      ))}
    </>
  )
}

/**
 * Huỷ và tạo lại (4.4): đơn mới thay đơn đang nhập trên máy, nên báo trước khi máy đang có đơn khác còn hàng (mục 3.3);
 * hoá đơn bán ngày khác thì doanh thu chuyển sang ngày thanh toán lại (trường hợp 26).
 */
function RecreateNotes({ order }: { order: OrderDetail }) {
  const { draft } = useDraftOrder()
  const replacesOtherOrder =
    draft !== null && draft.lines.length > 0 && draft.saved?.orderId !== order.id
  const saleDate = order.completedAt === null ? null : vietnamDateOf(new Date(order.completedAt))
  const movesRevenue = saleDate !== null && saleDate !== vietnamDateOf(new Date())
  return (
    <>
      {movesRevenue && (
        <p className="checkout-warning">
          Doanh thu {formatMoney(order.amountDue)} sẽ chuyển từ ngày {formatDate(saleDate)} sang
          ngày thanh toán lại.
        </p>
      )}
      {replacesOtherOrder && (
        <p className="checkout-warning">
          Máy đang có đơn khác chưa xong. Đơn tạo lại sẽ thay đơn đó trên máy này.
        </p>
      )}
    </>
  )
}

function explanationOf(mode: CancelMode): string {
  switch (mode) {
    case 'CANCEL_DRAFT':
      return 'Đơn lưu tạm chưa thu tiền: huỷ không ảnh hưởng quỹ và doanh thu.'
    case 'CANCEL_INVOICE':
      return 'Hoá đơn sẽ bị huỷ và ghi phiếu chi hoàn tiền. Hoá đơn vẫn giữ lại để tra cứu.'
    case 'CANCEL_AND_RECREATE':
      return 'Hoá đơn sẽ bị huỷ, ghi phiếu chi hoàn tiền, rồi mở đơn lưu tạm mới chép từ đơn này để sửa và thu lại.'
  }
}

function useCancelOrder(order: OrderDetail, mode: CancelMode, onClose: () => void) {
  const { draft, replaceDraft, startNewOrder } = useDraftOrder()
  const refreshSales = useRefreshSales()
  const navigate = useNavigate()

  return useMutation({
    mutationFn: async (reason: string) => {
      switch (mode) {
        case 'CANCEL_DRAFT':
          await salesApi.cancelDraft(order.id, reason)
          return null
        case 'CANCEL_INVOICE':
          await salesApi.cancelInvoice(order.id, reason)
          return null
        case 'CANCEL_AND_RECREATE':
          return salesApi.cancelAndRecreate(order.id, reason)
      }
    },
    onSuccess: async (recreated) => {
      // Đơn vừa huỷ đang mở trên máy này thì bỏ khỏi máy
      if (draft?.saved?.orderId === order.id) {
        startNewOrder()
      }
      await refreshSales()
      if (recreated !== null && draft !== null) {
        // 4.4: xong thì mở đơn lưu tạm mới ở M04
        replaceDraft(draftFromOrder(draft.userId, recreated))
        await navigate(cartPath)
        return
      }
      onClose()
    },
    onError: async (error) => {
      // Người khác vừa huỷ: tải lại để thấy dải Đã huỷ (M09)
      if (error instanceof ApiError && error.code === 'ORDER_ALREADY_CANCELLED') {
        await refreshSales()
      }
    },
  })
}
