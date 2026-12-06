import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { useNavigate } from 'react-router'
import { ApiError } from '../../../../shared/api/ApiError'
import { errorMessageOf } from '../../../../shared/api/errorMessages'
import { formatMoney } from '../../../../shared/format/money'
import { Sheet } from '../../../../shared/sheet/Sheet'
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

  return (
    <Sheet title={titles[mode]} onClose={onClose}>
      <form
        className="form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          const trimmed = reason.trim()
          if (!isDraft && trimmed.length < minInvoiceReasonLength) {
            setReasonError(errorMessageOf(new ApiError(null, 'INVALID_CANCEL_REASON')))
            return
          }
          setReasonError('')
          cancel.mutate(trimmed)
        }}
      >
        <p>{explanationOf(mode)}</p>
        {!isDraft && <RefundList order={order} />}
        <div className="field">
          <label className="field-label" htmlFor="cancel-reason">
            {isDraft ? 'Lý do (không bắt buộc)' : 'Lý do'}
            {!isDraft && <span className="required-mark"> *</span>}
          </label>
          <input
            id="cancel-reason"
            className="text-input"
            type="text"
            maxLength={maxReasonLength}
            value={reason}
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
          <button type="button" className="button" onClick={onClose}>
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

/** Hoàn đúng số đã thu vào từng quỹ: tiền mặt hoàn số thực giữ, không gồm tiền thối (4.4). */
function RefundList({ order }: { order: OrderDetail }) {
  const refundByFund = new Map<string, number>()
  for (const payment of order.payments) {
    refundByFund.set(payment.fundName, (refundByFund.get(payment.fundName) ?? 0) + payment.amount)
  }
  if (refundByFund.size === 0) {
    return <p className="note">Đơn 0đ: không có tiền hoàn.</p>
  }
  return (
    <dl className="cart-totals">
      {[...refundByFund].map(([fundName, amount]) => (
        <div key={fundName}>
          <dt>Hoàn từ {fundName}</dt>
          <dd className="amount">{formatMoney(amount)}</dd>
        </div>
      ))}
    </dl>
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
