import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { showFieldErrorsInForm } from '../../../shared/form/showFieldErrorsInForm'
import { OfflineSaveNote } from '../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { emptyToNull } from '../../../shared/form/emptyToNull'
import { Sheet } from '../../../shared/sheet/Sheet'
import { cashbookApi, type BankAccountRequest, type FundSummary } from './cashbookApi'
import { useRefreshCashbook } from './useCashbook'

// Fund.MaxNameLength, MaxBankNameLength, MaxAccountNumberLength ở máy chủ
const maxNameLength = 50
const maxBankNameLength = 100
const maxAccountNumberLength = 30

interface BankAccountSheetProps {
  /** Trống là thêm mới. */
  account: FundSummary | null
  onClose: () => void
}

/** Form tài khoản (M13): tên gợi nhớ bắt buộc, không trùng; tên ngân hàng, số tài khoản không bắt buộc. */
export function BankAccountSheet({ account, onClose }: BankAccountSheetProps) {
  const [name, setName] = useState(account?.name ?? '')
  const [bankName, setBankName] = useState(account?.bankName ?? '')
  const [accountNumber, setAccountNumber] = useState(account?.accountNumber ?? '')
  const [isDefault, setIsDefault] = useState(false)
  const [nameError, setNameError] = useState('')
  const refresh = useRefreshCashbook()
  // Ghi cần máy chủ (bảng 4.10)
  const isOnline = useOnlineStatus()
  const save = useMutation({
    mutationFn: (request: BankAccountRequest) =>
      account === null
        ? cashbookApi.createBankAccount(request, isDefault)
        : cashbookApi.updateBankAccount(account.id, request),
    onSuccess: async () => {
      await refresh()
      onClose()
    },
  })

  return (
    <Sheet title={account === null ? 'Thêm tài khoản' : 'Sửa tài khoản'} onClose={onClose}>
      <form
        className="form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          const trimmed = name.trim()
          if (trimmed === '') {
            const form = event.currentTarget
            showFieldErrorsInForm(form, () => {
              setNameError('Nhập tên gợi nhớ')
            })
            return
          }
          setNameError('')
          save.mutate({
            name: trimmed,
            bankName: emptyToNull(bankName),
            accountNumber: emptyToNull(accountNumber),
          })
        }}
      >
        <div className="field">
          <label className="field-label" htmlFor="bank-account-name">
            Tên gợi nhớ <span className="required-mark">*</span>
          </label>
          <input
            id="bank-account-name"
            className="text-input"
            type="text"
            maxLength={maxNameLength}
            value={name}
            aria-invalid={nameError !== ''}
            aria-describedby={nameError === '' ? undefined : 'bank-account-name-error'}
            onChange={(event) => {
              setName(event.target.value)
            }}
          />
          {nameError && (
            <p id="bank-account-name-error" className="field-error">
              {nameError}
            </p>
          )}
        </div>
        <div className="field">
          <label className="field-label" htmlFor="bank-account-bank">
            Tên ngân hàng
          </label>
          <input
            id="bank-account-bank"
            className="text-input"
            type="text"
            maxLength={maxBankNameLength}
            value={bankName}
            onChange={(event) => {
              setBankName(event.target.value)
            }}
          />
        </div>
        <div className="field">
          <label className="field-label" htmlFor="bank-account-number">
            Số tài khoản
          </label>
          <input
            id="bank-account-number"
            className="text-input"
            type="text"
            inputMode="numeric"
            maxLength={maxAccountNumberLength}
            value={accountNumber}
            onChange={(event) => {
              setAccountNumber(event.target.value)
            }}
          />
        </div>
        {account === null && (
          <label className="switch">
            <input
              type="checkbox"
              checked={isDefault}
              onChange={(event) => {
                setIsDefault(event.target.checked)
              }}
            />
            Đặt làm tài khoản mặc định
          </label>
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
