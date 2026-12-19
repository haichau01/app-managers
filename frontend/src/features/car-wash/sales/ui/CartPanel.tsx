import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { stepQuantity } from '../../../../calculations/quantity'
import { ApiError } from '../../../../shared/api/ApiError'
import { errorMessageForCode, errorMessageOf } from '../../../../shared/api/errorMessages'
import { formatDecimal, formatMoney } from '../../../../shared/format/money'
import { useOnlineStatus } from '../../../../shared/network/useOnlineStatus'
import {
  draftFromOrder,
  needsWholeQuantity,
  priceDraft,
  type DraftOrder,
  type DraftOrderLine,
} from '../domain/draftOrder'
import { salesApi, salesCatalogQueryKey } from '../salesApi'
import { checkoutPath, draftsListPath, newOrderPath } from '../salesPaths'
import { contactErrorsOf } from '../../common/contactRules'
import { ContactEditor, ContactSummary } from './ContactEditor'
import { lineDiscountLabel, orderDiscountLabel } from './discountLabels'
import { OrderDiscountSheet } from './OrderDiscountSheet'
import { SavedOrderOfflineWarning } from './SavedOrderOfflineWarning'
import { useRefreshSales } from './salesQueries'
import { useDraftOrder } from './useDraftOrder'
import { useSaveDraft } from './useSaveDraft'

interface CartPanelProps {
  draft: DraftOrder
  onEditLine: (line: DraftOrderLine) => void
  /** Trang giỏ hàng riêng (điện thoại) có nút Thêm hàng về M03; cột phải của M03 (máy tính) thì không cần. */
  showAddMore: boolean
  /** Tên đơn ở đầu khung; trang giỏ hàng riêng đã có tên ở thanh đầu trang nên bỏ trống. */
  title?: string
}

/** M04: kiểm tra đơn trước khi lưu hoặc thu tiền. Tiền xem trước theo 6.1; máy chủ tính lại. */
export function CartPanel({ draft, onEditLine, showAddMore, title }: CartPanelProps) {
  const { dispatch } = useDraftOrder()
  const [isEditingContact, setIsEditingContact] = useState(false)
  const [isEditingDiscount, setIsEditingDiscount] = useState(false)
  const saveDraft = useSaveDraft()
  const isOnline = useOnlineStatus()
  const pricing = priceDraft(draft)
  const hasLines = draft.lines.length > 0
  const hasWholeQuantityError = draft.lines.some(needsWholeQuantity)
  const hasContactError =
    Object.keys(contactErrorsOf(draft.licensePlate, draft.customerPhone)).length > 0
  const canPay = hasLines && pricing.ok && !hasWholeQuantityError && !hasContactError

  return (
    <section className="cart" aria-label="Giỏ hàng">
      {(title !== undefined || draft.saved) && (
        <div className="cart-header">
          {title !== undefined && <h2 className="cart-title">{title}</h2>}
          {draft.saved && <CancelDraftButton orderId={draft.saved.orderId} />}
        </div>
      )}
      <SavedOrderOfflineWarning draft={draft} />
      {isEditingContact ? (
        <ContactEditor
          draft={draft}
          onDone={() => {
            setIsEditingContact(false)
          }}
        />
      ) : (
        <ContactSummary
          draft={draft}
          onEdit={() => {
            setIsEditingContact(true)
          }}
        />
      )}
      {hasLines && <h3 className="cart-section-title">Hàng hoá ({draft.lines.length})</h3>}
      {hasLines ? (
        <ul className="cart-lines" aria-label="Các dòng hàng">
          {draft.lines.map((line, index) => (
            <CartLine
              key={line.key}
              line={line}
              lineAmount={pricing.ok ? (pricing.price.lines[index]?.lineAmount ?? null) : null}
              onEdit={() => {
                onEditLine(line)
              }}
              onQuantityChange={(quantity) => {
                dispatch({ type: 'updateLine', line: { ...line, quantity } })
              }}
            />
          ))}
        </ul>
      ) : (
        <p className="screen-state">Chưa chọn hàng hoá/dịch vụ</p>
      )}
      {showAddMore && (
        <Link className="button full-width button-dashed" to={newOrderPath}>
          + Thêm hàng
        </Link>
      )}
      <div className="cart-footer">
        <dl className="cart-totals">
          <div>
            <dt>Tổng thành tiền</dt>
            <dd className="amount">
              {pricing.ok ? formatMoney(pricing.price.totalLineAmount) : '–'}
            </dd>
          </div>
          <div>
            <dt>
              <button
                type="button"
                className="link-button"
                disabled={!hasLines}
                onClick={() => {
                  setIsEditingDiscount(true)
                }}
              >
                Giảm giá cả đơn {orderDiscountLabel(draft.orderDiscount)}
                <span className="link-arrow" aria-hidden="true">
                  ›
                </span>
              </button>
            </dt>
            <dd
              className={
                pricing.ok && pricing.price.orderDiscountAmount > 0n
                  ? 'amount cart-discount-amount'
                  : 'amount'
              }
            >
              {pricing.ok ? discountText(pricing.price.orderDiscountAmount) : '–'}
            </dd>
          </div>
          <div className="cart-amount-due">
            <dt>Khách phải trả</dt>
            <dd className="amount">{pricing.ok ? formatMoney(pricing.price.amountDue) : '–'}</dd>
          </div>
        </dl>
        {!pricing.ok && hasLines && (
          <p className="form-error" role="alert">
            {errorMessageForCode(pricing.error)}
          </p>
        )}
        <SaveDraftError
          error={saveDraft.error}
          draft={draft}
          onReloaded={() => {
            saveDraft.reset()
          }}
        />
        <div className="cart-actions">
          {/* Lưu tạm cần máy chủ: mất mạng thì mờ (M04) */}
          <button
            type="button"
            className="button"
            disabled={!canPay || !isOnline || saveDraft.isPending}
            onClick={() => {
              saveDraft.mutate()
            }}
          >
            {saveDraft.isPending ? 'Đang lưu...' : 'Lưu tạm'}
          </button>
          {canPay ? (
            <Link className="button-primary" to={checkoutPath}>
              Thanh toán
            </Link>
          ) : (
            <button type="button" className="button-primary" disabled>
              Thanh toán
            </button>
          )}
        </div>
      </div>
      {isEditingDiscount && (
        <OrderDiscountSheet
          discount={draft.orderDiscount}
          onClose={() => {
            setIsEditingDiscount(false)
          }}
          onApply={(discount) => {
            dispatch({ type: 'setOrderDiscount', discount })
            setIsEditingDiscount(false)
          }}
        />
      )}
    </section>
  )
}

interface CartLineProps {
  line: DraftOrderLine
  lineAmount: bigint | null
  onEdit: () => void
  onQuantityChange: (quantity: string) => void
}

/** Mỗi dòng: tên và thành tiền; −/+ số lượng, đơn giá, ô giảm giá luôn hiện (M04). Bấm tên hoặc ô giảm mở M05. */
function CartLine({ line, lineAmount, onEdit, onQuantityChange }: CartLineProps) {
  const decreased = stepQuantity(line.quantity, -1)
  const increased = stepQuantity(line.quantity, 1)
  return (
    <li className="cart-line">
      <span className="cart-line-top">
        <button type="button" className="cart-line-name" onClick={onEdit}>
          {line.productName}
        </button>
        <span className="amount cart-line-amount">
          {lineAmount === null ? '–' : formatMoney(lineAmount)}
        </span>
      </span>
      {line.note && <span className="note cart-line-note">{line.note}</span>}
      {needsWholeQuantity(line) && (
        <span className="form-error cart-line-error">
          Hàng hoá này chỉ bán số lượng nguyên. Bấm tên hàng để sửa.
        </span>
      )}
      <span className="cart-line-controls">
        <span className="cart-line-quantity">
          <button
            type="button"
            className="button quantity-step"
            aria-label={`Bớt 1 ${line.productName}`}
            disabled={decreased === null}
            onClick={() => {
              if (decreased !== null) {
                onQuantityChange(decreased)
              }
            }}
          >
            −
          </button>
          <span>
            <span className="visually-hidden">Số lượng </span>
            {formatDecimal(line.quantity)}
          </span>
          <button
            type="button"
            className="button quantity-step"
            aria-label={`Thêm 1 ${line.productName}`}
            disabled={increased === null}
            onClick={() => {
              if (increased !== null) {
                onQuantityChange(increased)
              }
            }}
          >
            +
          </button>
        </span>
        <span className="cart-line-price">
          <span className="visually-hidden">Đơn giá </span>
          {formatMoney(line.unitPrice)}
        </span>
        <button type="button" className="discount-chip" onClick={onEdit}>
          Giảm <strong>{lineDiscountLabel(line.discount)}</strong>
        </button>
      </span>
    </li>
  )
}

/** Số giảm cả đơn ghi dấu trừ: "−75.000đ"; không giảm thì "0đ". */
function discountText(amount: bigint): string {
  return amount === 0n ? formatMoney(amount) : `−${formatMoney(amount)}`
}

/** Lỗi Lưu tạm, kèm cách làm tiếp: tải lại đơn khi máy khác vừa sửa, tải lại hàng hoá khi giá vừa đổi (M04). */
interface SaveDraftErrorProps {
  error: Error | null
  draft: DraftOrder
  /** Đã tải lại đơn: bỏ câu lỗi cũ. */
  onReloaded: () => void
}

function SaveDraftError({ error, draft, onReloaded }: SaveDraftErrorProps) {
  const { replaceDraft, startNewOrder } = useDraftOrder()
  const queryClient = useQueryClient()
  const orderId = draft.saved?.orderId ?? orderIdOf(error)
  const reload = useMutation({
    mutationFn: (id: number) => salesApi.get(id),
    onSuccess: (order) => {
      replaceDraft(draftFromOrder(draft.userId, order))
      onReloaded()
    },
  })
  if (error === null) {
    return null
  }
  const code = error instanceof ApiError ? error.code : ''
  return (
    <div className="form-error" role="alert">
      <p>{errorMessageOf(error)}</p>
      {reload.error && <p>{errorMessageOf(reload.error)}</p>}
      {code === 'ORDER_VERSION_CONFLICT' && orderId !== null && (
        <button
          type="button"
          className="button"
          disabled={reload.isPending}
          onClick={() => {
            reload.mutate(orderId)
          }}
        >
          Tải lại
        </button>
      )}
      {code === 'PRICE_CHANGED' && (
        <button
          type="button"
          className="button"
          onClick={() => {
            void queryClient.invalidateQueries({ queryKey: salesCatalogQueryKey })
          }}
        >
          Tải lại hàng hoá
        </button>
      )}
      {code === 'ORDER_NOT_DRAFT' && (
        <button type="button" className="button" onClick={startNewOrder}>
          Bỏ đơn này trên máy
        </button>
      )}
    </div>
  )
}

// Lần lưu đầu đã ghi mà máy không nhận phản hồi: đơn trên máy chưa có id, máy chủ gửi kèm id trong lỗi (4.3 trường hợp 5)
function orderIdOf(error: Error | null): number | null {
  if (!(error instanceof ApiError)) {
    return null
  }
  const orderId = error.problem.orderId
  return typeof orderId === 'number' ? orderId : null
}

/** ⋯ → Huỷ đơn: đơn lưu tạm, lý do không bắt buộc, không ảnh hưởng quỹ và doanh thu (4.4). */
function CancelDraftButton({ orderId }: { orderId: number }) {
  const { startNewOrder } = useDraftOrder()
  const refreshSales = useRefreshSales()
  const navigate = useNavigate()
  const isOnline = useOnlineStatus()
  const [isConfirming, setIsConfirming] = useState(false)
  const [reason, setReason] = useState('')
  const cancel = useMutation({
    mutationFn: () => salesApi.cancelDraft(orderId, reason.trim()),
    onSuccess: async () => {
      startNewOrder()
      await refreshSales()
      await navigate(draftsListPath, { state: { notice: 'Đã huỷ đơn lưu tạm' } })
    },
  })

  if (!isConfirming) {
    return (
      <button
        type="button"
        className="button button-danger"
        disabled={!isOnline}
        onClick={() => {
          setIsConfirming(true)
        }}
      >
        Huỷ đơn
      </button>
    )
  }
  return (
    <div className="confirm-panel">
      <p>Huỷ đơn lưu tạm này? Đơn không tính doanh thu và quỹ.</p>
      <label className="field-label" htmlFor="cancel-draft-reason">
        Lý do (không bắt buộc)
      </label>
      <input
        id="cancel-draft-reason"
        className="text-input"
        type="text"
        maxLength={200}
        value={reason}
        onChange={(event) => {
          setReason(event.target.value)
        }}
      />
      {cancel.error && <p className="form-error">{errorMessageOf(cancel.error)}</p>}
      <div className="confirm-actions">
        <button
          type="button"
          className="button"
          onClick={() => {
            setIsConfirming(false)
          }}
        >
          Ở lại
        </button>
        <button
          type="button"
          className="button button-danger"
          disabled={!isOnline || cancel.isPending}
          onClick={() => {
            cancel.mutate()
          }}
        >
          {cancel.isPending ? 'Đang huỷ...' : 'Xác nhận huỷ'}
        </button>
      </div>
    </div>
  )
}
