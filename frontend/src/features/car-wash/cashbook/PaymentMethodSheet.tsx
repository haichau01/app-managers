import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { showFieldErrorsInForm } from '../../../shared/form/showFieldErrorsInForm'
import { OfflineSaveNote } from '../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { Sheet } from '../../../shared/sheet/Sheet'
import {
  cashbookApi,
  type FundSummary,
  type PaymentMethodKind,
  type PaymentMethodRequest,
  type PaymentMethodSummary,
} from './cashbookApi'
import { paymentMethodKindLabel, paymentMethodKinds } from './cashbookLabels'
import { useRefreshCashbook } from './useCashbook'

// PaymentMethod.MaxNameLength ở máy chủ
const maxNameLength = 50

interface PaymentMethodSheetProps {
  /** Trống là thêm mới. */
  method: PaymentMethodSummary | null
  funds: readonly FundSummary[]
  onClose: () => void
}

/** Form hình thức (M20): tên không trùng; loại Tiền mặt hoặc Chuyển khoản, không đổi loại sau khi đã dùng. */
export function PaymentMethodSheet({ method, funds, onClose }: PaymentMethodSheetProps) {
  const [name, setName] = useState(method?.name ?? '')
  const [kind, setKind] = useState<PaymentMethodKind>(method?.kind ?? 'BANK_TRANSFER')
  const [defaultFundId, setDefaultFundId] = useState<number | null>(method?.defaultFundId ?? null)
  const [nameError, setNameError] = useState('')
  const refresh = useRefreshCashbook()
  const accounts = funds.filter((fund) => fund.kind === 'BANK_ACCOUNT' && fund.isActive)
  // Ghi cần máy chủ (bảng 4.10)
  const isOnline = useOnlineStatus()
  const save = useMutation({
    mutationFn: (request: PaymentMethodRequest) =>
      method === null
        ? cashbookApi.createPaymentMethod(request)
        : cashbookApi.updatePaymentMethod(method.id, request),
    onSuccess: async () => {
      await refresh()
      onClose()
    },
  })

  return (
    <Sheet title={method === null ? 'Thêm hình thức' : 'Sửa hình thức'} onClose={onClose}>
      <form
        className="form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          const trimmed = name.trim()
          if (trimmed === '' || trimmed.length > maxNameLength) {
            const form = event.currentTarget
            showFieldErrorsInForm(form, () => {
              setNameError(`Nhập tên, tối đa ${String(maxNameLength)} ký tự`)
            })
            return
          }
          setNameError('')
          save.mutate({
            name: trimmed,
            kind,
            // Tiền mặt luôn vào quỹ tiền mặt, máy chủ tự chọn (9.3)
            defaultFundId: kind === 'CASH' ? null : defaultFundId,
          })
        }}
      >
        <div className="field">
          <label className="field-label" htmlFor="payment-method-name">
            Tên <span className="required-mark">*</span>
          </label>
          <input
            id="payment-method-name"
            className="text-input"
            type="text"
            maxLength={maxNameLength}
            value={name}
            aria-invalid={nameError !== ''}
            aria-describedby={nameError === '' ? undefined : 'payment-method-name-error'}
            onChange={(event) => {
              setName(event.target.value)
            }}
          />
          {nameError && (
            <p id="payment-method-name-error" className="field-error">
              {nameError}
            </p>
          )}
        </div>
        <fieldset className="plain-fieldset" disabled={method?.hasPayments}>
          <legend className="field-label">Loại</legend>
          <div className="filter-buttons filter-segments">
            {paymentMethodKinds.map((candidate) => (
              <button
                key={candidate}
                type="button"
                className="filter-button"
                aria-pressed={kind === candidate}
                onClick={() => {
                  setKind(candidate)
                }}
              >
                {paymentMethodKindLabel(candidate)}
              </button>
            ))}
          </div>
          {method?.hasPayments && (
            <p className="note">Đã dùng để thu tiền nên không đổi loại được.</p>
          )}
        </fieldset>
        {kind === 'BANK_TRANSFER' && (
          <div className="field">
            <label className="field-label" htmlFor="payment-method-fund">
              Tài khoản nhận tiền
            </label>
            <select
              id="payment-method-fund"
              className="text-input"
              value={defaultFundId ?? ''}
              onChange={(event) => {
                setDefaultFundId(event.target.value === '' ? null : Number(event.target.value))
              }}
            >
              <option value="">Tài khoản mặc định lúc thu</option>
              {accounts.map((account) => (
                <option key={account.id} value={account.id}>
                  {account.name}
                </option>
              ))}
            </select>
          </div>
        )}
        {save.error && (
          <p className="form-error" role="alert">
            {errorMessageOf(save.error)}
          </p>
        )}
        <OfflineSaveNote isOnline={isOnline} />
        <button
          type="submit"
          className="button-primary full-width"
          disabled={!isOnline || save.isPending}
        >
          {save.isPending ? 'Đang lưu...' : 'Lưu'}
        </button>
      </form>
    </Sheet>
  )
}
