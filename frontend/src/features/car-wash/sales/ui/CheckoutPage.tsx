import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { useSession } from '../../../auth/session'
import { canManageCarWash } from '../../../auth/userRole'
import { ApiError } from '../../../../shared/api/ApiError'
import { errorMessageOf } from '../../../../shared/api/errorMessages'
import { CloseIcon } from '../../../../shared/CloseIcon'
import { MoneyInput } from '../../../../shared/form/MoneyInput'
import { formatTime } from '../../../../shared/format/dateTime'
import { formatMoney } from '../../../../shared/format/money'
import { useOnlineStatus } from '../../../../shared/network/useOnlineStatus'
import { PageHeader } from '../../../../shared/PageHeader'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import { priceDraft, toOrderRequest, type DraftOrder } from '../domain/draftOrder'
import {
  addPart,
  amountOf,
  canAddPart,
  canChooseMethod,
  checkPaymentForm,
  checkPaymentFormWithDebt,
  chooseMethod,
  exactAmountFor,
  remainingAmount,
  removePart,
  selectPart,
  setAmount,
  setFund,
  startPaymentForm,
  toPaymentRequests,
  type PaymentForm,
  type PaymentFormPart,
} from '../domain/paymentForm'
import type { CustomerSummary } from '../../customers/customersApi'
import type { PaymentOptions } from '../salesApi'
import { cartPath, newOrderPath, orderDetailPath } from '../salesPaths'
import { usePaymentOptions } from './salesQueries'
import { DeviceNotConnectedError, useCheckout, type CheckoutState } from './useCheckout'
import { CheckoutOrderSummary } from './CheckoutOrderSummary'
import { DebtorPicker } from './DebtorPicker'
import { orderTitleOf } from './orderTitle'
import { receiptOfDraft } from './receipt'
import { ReceiptSheet } from './ReceiptSheet'
import { SavedOrderOfflineWarning } from './SavedOrderOfflineWarning'
import { useDraftOrder } from './useDraftOrder'
import './sales.css'

// M06: nút tiền nhanh ngoài "Đúng số"
const quickCashAmounts = [
  { amount: 100_000n, label: '100k' },
  { amount: 200_000n, label: '200k' },
  { amount: 500_000n, label: '500k' },
]
const backToCart = { to: cartPath, label: 'Giỏ hàng' }
// Chủ tiệm thêm tài khoản ở Cài đặt, mục Tài khoản và quỹ (M13)
const fundsSettingsPath = '/settings/funds'

/** M06: nhập các khoản khách trả, theo quy tắc 13–15. Máy chủ tính lại tiền và kiểm tra theo 4.3. */
export function CheckoutPage() {
  const { draft, dispatch } = useDraftOrder()
  const optionsQuery = usePaymentOptions()
  // Đang gửi hay đang hỏi lại kết quả thì ẩn nút quay lại: rời màn là mất câu dặn đừng thu tiền lần nữa (M06)
  const [isPaymentInFlight, setIsPaymentInFlight] = useState(false)

  const [isPreviewing, setIsPreviewing] = useState(false)
  const isDraftLoaded = draft !== null

  // Mã lần thanh toán sinh khi mở M06, sau khi đã đọc đơn trên máy; đã có thì giữ (4.3)
  useEffect(() => {
    if (isDraftLoaded) {
      dispatch({ type: 'startPayment', paymentAttemptId: crypto.randomUUID() })
    }
  }, [isDraftLoaded, dispatch])

  if (draft === null) {
    return <p className="screen-state">Đang mở đơn...</p>
  }
  const pricing = priceDraft(draft)
  if (draft.lines.length === 0 || !pricing.ok) {
    // Vẫn có tiêu đề và nút quay lại như các trang khác
    return (
      <div className="checkout-page">
        <PageHeader title="Thanh toán" back={backToCart} />
        <div className="screen-state">
          <p>Đơn chưa có hàng hoặc còn dòng chưa đúng.</p>
          <Link className="button" to={newOrderPath}>
            Về đơn đang nhập
          </Link>
        </div>
      </div>
    )
  }

  return (
    <div className="checkout-page">
      {/* Đang gửi thanh toán thì không cho quay lại giỏ hàng */}
      <PageHeader
        title="Thanh toán"
        back={isPaymentInFlight ? undefined : backToCart}
        actions={
          <button
            type="button"
            className="button button-plain"
            onClick={() => {
              setIsPreviewing(true)
            }}
          >
            Xem trước
          </button>
        }
      />
      {isPreviewing && (
        <ReceiptSheet
          receipt={receiptOfDraft(draft, pricing.price)}
          onClose={() => {
            setIsPreviewing(false)
          }}
        />
      )}
      {/* Máy tính: hai cột, tóm tắt đơn bên trái, khoản thanh toán bên phải (M06) */}
      <div className="checkout-columns">
        <CheckoutOrderSummary draft={draft} price={pricing.price} />
        <div className="checkout-payment">
          <div className="checkout-amount-due">
            <span className="checkout-amount-label">Khách phải trả</span>
            <strong className="amount">{formatMoney(pricing.price.amountDue)}</strong>
            <span className="note">
              {[orderTitleOf(draft), draft.licensePlate].filter((part) => part !== '').join(' · ')}
            </span>
          </div>
          <SavedOrderOfflineWarning draft={draft} />
          <ScreenStateView
            state={queryScreenState(optionsQuery)}
            emptyMessage=""
            onRetry={() => {
              void optionsQuery.refetch()
            }}
          >
            {(options) => (
              <CheckoutForm
                draft={draft}
                amountDue={pricing.price.amountDue}
                options={options}
                onSendingChange={setIsPaymentInFlight}
              />
            )}
          </ScreenStateView>
        </div>
      </div>
    </div>
  )
}

interface CheckoutFormProps {
  draft: DraftOrder
  amountDue: bigint
  options: PaymentOptions
  onSendingChange: (isSending: boolean) => void
}

function CheckoutForm({ draft, amountDue, options, onSendingChange }: CheckoutFormProps) {
  const checkout = useCheckout()
  const isOnline = useOnlineStatus()
  const [form, setForm] = useState<PaymentForm | null>(() =>
    startPaymentForm(amountDue, options, crypto.randomUUID()),
  )
  const [isDebtOn, setIsDebtOn] = useState(false)
  const [debtor, setDebtor] = useState<CustomerSummary | null>(null)
  const isZeroOrder = amountDue === 0n
  const isBusy = isSending(checkout.state)

  useEffect(() => {
    onSendingChange(isBusy)
  }, [isBusy, onSendingChange])
  // Chưa có mã lần thanh toán thì chưa gửi được: gửi không mã là mất chống trùng (4.3)
  // Mất mạng vẫn Hoàn tất được: đơn lưu chờ đồng bộ (mục 4.10)
  const canSend = !isBusy && draft.paymentAttemptId !== null

  function complete(payingForm: PaymentForm | null, debtCustomerId: number | null) {
    if (draft.paymentAttemptId === null) {
      return
    }
    const paidParts = payingForm?.parts.filter((part) => amountOf(part) > 0n) ?? []
    checkout.submit(
      {
        order: toOrderRequest(draft),
        paymentAttemptId: draft.paymentAttemptId,
        expectedAmountDue: Number(amountDue),
        payments: payingForm === null ? [] : toPaymentRequests(payingForm),
        ...(debtCustomerId === null ? {} : { debtCustomerId }),
      },
      paidParts.map((part) => part.methodName),
    )
  }

  // Đơn 0đ: ẩn phần nhập, không có khoản thanh toán (M06, quy tắc 13)
  if (isZeroOrder) {
    return (
      <>
        <CheckoutStatus state={checkout.state} draft={draft} />
        <OfflineNote isOnline={isOnline} />
        <button
          type="button"
          className="button-primary full-width sticky-action"
          disabled={!canSend}
          onClick={() => {
            complete(null, null)
          }}
        >
          {isBusy ? 'Đang gửi...' : 'Hoàn tất đơn 0đ'}
        </button>
      </>
    )
  }
  if (form === null) {
    return <p className="form-error">Chưa có hình thức thanh toán nào đang dùng.</p>
  }

  const shortfall = remainingAmount(form, amountDue)
  // M06: ngoại tuyến thì ẩn Ghi nợ, phải thu đủ; không còn thiếu thì ẩn
  const canRecordDebt = isOnline && shortfall > 0n
  const isDebt = canRecordDebt && isDebtOn
  const check = isDebt
    ? checkPaymentFormWithDebt(form, amountDue)
    : checkPaymentForm(form, amountDue)
  const blockReason = blockReasonOf(check, isDebt, debtor)
  const entered = form.parts.reduce((total, part) => total + amountOf(part), 0n)
  const selectedPart = form.parts.find((part) => part.key === form.selectedKey)
  const selectedNumber = form.parts.findIndex((part) => part.key === form.selectedKey) + 1

  return (
    <div className="checkout-form">
      <fieldset className="checkout-fields" disabled={isBusy}>
        <legend className="visually-hidden">Các khoản khách trả</legend>
        {/* Từ hai khoản: nói rõ nút hình thức đổi khoản nào, không chỉ dựa vào viền xanh (M06) */}
        {form.parts.length > 1 && (
          <p className="note checkout-selected-part">
            Hình thức của <strong>khoản {selectedNumber}</strong> (đang chọn)
          </p>
        )}
        <div
          className="filter-buttons filter-segments payment-methods"
          role="group"
          aria-label="Hình thức"
        >
          {options.paymentMethods.map((method) => (
            <button
              key={method.id}
              type="button"
              className="filter-button"
              aria-pressed={selectedPart?.methodId === method.id}
              disabled={!canChooseMethod(form, method)}
              onClick={() => {
                setForm(chooseMethod(form, method, amountDue, options))
              }}
            >
              {method.name}
            </button>
          ))}
        </div>
        <ol className="payment-parts">
          {form.parts.map((part, index) => (
            <PaymentPartFields
              key={part.key}
              part={part}
              number={index + 1}
              form={form}
              amountDue={amountDue}
              options={options}
              onChange={setForm}
            />
          ))}
        </ol>
        <AddPartButton form={form} amountDue={amountDue} options={options} onChange={setForm} />
        {canRecordDebt && (
          <DebtSection
            isOn={isDebtOn}
            shortfall={shortfall}
            debtor={debtor}
            onToggle={setIsDebtOn}
            onChooseDebtor={setDebtor}
          />
        )}
      </fieldset>
      <div className="cart-footer">
        <dl className="cart-totals">
          <div>
            <dt>Đã nhập</dt>
            <dd className="amount">{formatMoney(entered)}</dd>
          </div>
          <div>
            <dt>Còn thiếu</dt>
            <dd className="amount">{formatMoney(shortfall)}</dd>
          </div>
          <div className="cart-amount-due checkout-change">
            <dt>Tiền thối</dt>
            <dd className="amount">
              {check.ok ? formatMoney(check.settlement.changeAmount) : '–'}
            </dd>
          </div>
        </dl>
        <p className="form-error" aria-live="polite">
          {blockReason}
        </p>
        <CheckoutStatus state={checkout.state} draft={draft} />
        <OfflineNote isOnline={isOnline} />
        <button
          type="button"
          className="button-primary full-width"
          disabled={blockReason !== '' || !canSend}
          onClick={() => {
            complete(form, isDebt ? (debtor?.id ?? null) : null)
          }}
        >
          {isBusy ? 'Đang gửi...' : 'Hoàn tất'}
        </button>
      </div>
    </div>
  )
}

interface PaymentPartFieldsProps {
  part: PaymentFormPart
  number: number
  form: PaymentForm
  amountDue: bigint
  options: PaymentOptions
  onChange: (form: PaymentForm) => void
}

/** Một khoản: tiền mặt có ô khách đưa và nút tiền nhanh; chuyển khoản có ô chọn tài khoản (M06). */
function PaymentPartFields({
  part,
  number,
  form,
  amountDue,
  options,
  onChange,
}: PaymentPartFieldsProps) {
  const isSelected = form.parts.length > 1 && part.key === form.selectedKey
  const amountId = `payment-amount-${part.key}`
  const isCash = part.kind === 'CASH'
  return (
    <li
      className="payment-part"
      data-selected={isSelected}
      onFocus={() => {
        if (part.key !== form.selectedKey) {
          onChange(selectPart(form, part.key))
        }
      }}
    >
      <div className="payment-part-header">
        <span className="payment-part-title">
          {number}. {part.methodName}
          {isSelected && <span className="visually-hidden"> (đang chọn)</span>}
        </span>
        {form.parts.length > 1 && (
          <button
            type="button"
            className="icon-button-plain"
            aria-label={`Xoá khoản ${String(number)}`}
            onClick={() => {
              onChange(removePart(form, part.key))
            }}
          >
            <CloseIcon />
          </button>
        )}
      </div>
      {!isCash && (
        <ReceivingAccountField
          part={part}
          options={options}
          onChange={(fundId) => {
            onChange(setFund(form, part.key, fundId))
          }}
        />
      )}
      <div className="payment-part-row">
        <label htmlFor={amountId}>{isCash ? 'Khách đưa' : 'Số tiền'}</label>
        <MoneyInput
          id={amountId}
          value={part.amountDigits}
          onChange={(digits) => {
            onChange(setAmount(form, part.key, digits))
          }}
        />
      </div>
      {isCash && (
        <div className="quick-cash" role="group" aria-label="Tiền nhanh">
          <button
            type="button"
            className="filter-button"
            onClick={() => {
              const exact = exactAmountFor(form, part.key, amountDue)
              onChange(setAmount(form, part.key, exact === 0n ? '' : exact.toString()))
            }}
          >
            Đúng số
          </button>
          {quickCashAmounts.map(({ amount, label }) => (
            <button
              key={amount.toString()}
              type="button"
              className="filter-button"
              aria-label={formatMoney(amount)}
              onClick={() => {
                onChange(setAmount(form, part.key, amount.toString()))
              }}
            >
              {label}
            </button>
          ))}
        </div>
      )}
    </li>
  )
}

interface ReceivingAccountFieldProps {
  part: PaymentFormPart
  options: PaymentOptions
  onChange: (fundId: number) => void
}

function ReceivingAccountField({ part, options, onChange }: ReceivingAccountFieldProps) {
  const { user } = useSession()
  const fieldId = `payment-fund-${part.key}`
  if (options.accounts.length === 0) {
    return (
      <div className="form-error" role="alert">
        <p>Chưa có tài khoản nhận tiền.</p>
        {canManageCarWash(user.role) && (
          <Link className="button" to={fundsSettingsPath}>
            Thêm tài khoản
          </Link>
        )}
      </div>
    )
  }
  return (
    <div className="payment-part-row">
      <label htmlFor={fieldId}>Vào tài khoản</label>
      <select
        id={fieldId}
        className="text-input"
        value={part.fundId ?? ''}
        onChange={(event) => {
          onChange(Number(event.target.value))
        }}
      >
        {part.fundId === null && <option value="">Chọn tài khoản</option>}
        {options.accounts.map((account) => (
          <option key={account.id} value={account.id}>
            {account.isDefault ? `${account.name} (mặc định)` : account.name}
          </option>
        ))}
      </select>
    </div>
  )
}

interface AddPartButtonProps {
  form: PaymentForm
  amountDue: bigint
  options: PaymentOptions
  onChange: (form: PaymentForm) => void
}

function AddPartButton({ form, amountDue, options, onChange }: AddPartButtonProps) {
  const hasNoShortfall = remainingAmount(form, amountDue) === 0n
  return (
    <div className="field">
      <button
        type="button"
        className="button full-width button-dashed"
        disabled={!canAddPart(form, amountDue, options)}
        aria-describedby={hasNoShortfall ? 'add-part-hint' : undefined}
        onClick={() => {
          onChange(addPart(form, amountDue, options, crypto.randomUUID()))
        }}
      >
        + Thêm khoản
      </button>
      {hasNoShortfall && (
        <p id="add-part-hint" className="note add-part-hint">
          Giảm số tiền ở khoản trên để thêm khoản
        </p>
      )}
    </div>
  )
}

function OfflineNote({ isOnline }: { isOnline: boolean }) {
  if (isOnline) {
    return null
  }
  return <p className="note">Mất mạng: đơn sẽ lưu trên máy này, có mạng lại thì tự gửi.</p>
}

interface DebtSectionProps {
  isOn: boolean
  shortfall: bigint
  debtor: CustomerSummary | null
  onToggle: (isOn: boolean) => void
  onChooseDebtor: (debtor: CustomerSummary | null) => void
}

/** Ghi nợ phần còn thiếu (M06, F41): bật thì bắt buộc chọn khách. */
function DebtSection({ isOn, shortfall, debtor, onToggle, onChooseDebtor }: DebtSectionProps) {
  return (
    <div className="debt-section">
      <label className="switch">
        <input
          type="checkbox"
          checked={isOn}
          onChange={(event) => {
            onToggle(event.target.checked)
          }}
        />
        Ghi nợ phần còn thiếu ({formatMoney(shortfall)})
      </label>
      {isOn && <DebtorPicker shortfall={shortfall} debtor={debtor} onChange={onChooseDebtor} />}
    </div>
  )
}

/** Lý do Hoàn tất mờ; trống là gửi được. */
function blockReasonOf(
  check: ReturnType<typeof checkPaymentForm>,
  isDebt: boolean,
  debtor: CustomerSummary | null,
): string {
  if (!check.ok) {
    return check.reason
  }
  return isDebt && debtor === null ? 'Chọn khách nợ.' : ''
}

interface CheckoutStatusProps {
  state: CheckoutState
  draft: DraftOrder
}

/** Câu báo sau khi gửi: đang kiểm tra kết quả, máy khác đã thu, lỗi khác (M06, 4.3). */
function CheckoutStatus({ state, draft }: CheckoutStatusProps) {
  switch (state.kind) {
    case 'idle':
    case 'sending':
      return null
    case 'checking':
      return (
        <p className="checkout-warning" role="status">
          Đang kiểm tra kết quả, đừng thu tiền lần nữa.
        </p>
      )
    case 'failed':
      return <CheckoutError error={state.error} draft={draft} />
  }
}

function CheckoutError({ error, draft }: { error: unknown; draft: DraftOrder }) {
  const { startNewOrder } = useDraftOrder()
  const navigate = useNavigate()
  const code = error instanceof ApiError ? error.code : ''
  if (error instanceof DeviceNotConnectedError) {
    return (
      <p className="form-error" role="alert">
        {error.message}
      </p>
    )
  }

  if (error instanceof ApiError && code === 'ALREADY_PAID') {
    const orderId = Number(error.problem.orderId)
    const completedAt = String(error.problem.completedAt)
    return (
      <div className="checkout-warning" role="alert">
        <p>Đơn đã được thu tiền trên máy khác lúc {formatTime(completedAt)}. Đừng thu thêm tiền.</p>
        <button
          type="button"
          className="button"
          onClick={() => {
            startNewOrder()
            void navigate(orderDetailPath(orderId))
          }}
        >
          Xem hoá đơn
        </button>
      </div>
    )
  }
  return (
    <div className="form-error" role="alert">
      <p>{errorMessageOf(error)}</p>
      {(code === 'ORDER_CANCELLED' || code === 'ORDER_NOT_DRAFT') && (
        <button type="button" className="button" onClick={startNewOrder}>
          Bỏ đơn này trên máy
        </button>
      )}
      {draft.lines.length > 0 && code !== 'ORDER_CANCELLED' && code !== 'ORDER_NOT_DRAFT' && (
        <Link className="button" to={cartPath}>
          Về giỏ hàng
        </Link>
      )}
    </div>
  )
}

function isSending(state: CheckoutState): boolean {
  return state.kind === 'sending' || state.kind === 'checking'
}
