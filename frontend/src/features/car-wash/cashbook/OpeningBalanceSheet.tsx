import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { showFieldErrorsInForm } from '../../../shared/form/showFieldErrorsInForm'
import { vietnamDateOf } from '../../../shared/format/dateTime'
import { MoneyInput } from '../../../shared/form/MoneyInput'
import { RequiredField } from '../../../shared/form/RequiredField'
import { Sheet } from '../../../shared/sheet/Sheet'
import { cashbookApi, type FundSummary } from './cashbookApi'
import { maxCashbookAmount } from './cashbookLimits'
import { useRefreshFundEntries } from './useCashbook'
import { OfflineSaveNote } from '../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'

interface OpeningBalanceSheetProps {
  fund: FundSummary
  onClose: () => void
}

interface OpeningRequest {
  readonly openingBalance: number
  readonly startDate: string
}

/**
 * M13: sửa số dư ban đầu và ngày bắt đầu của một quỹ, có nhật ký ở máy chủ. Số nguyên, cho phép âm, tối đa
 * ±999.999.999.999đ (T42). Ngày bắt đầu không ở tương lai; máy chủ kiểm tra thêm không sau giao dịch đầu tiên.
 */
export function OpeningBalanceSheet({ fund, onClose }: OpeningBalanceSheetProps) {
  const today = vietnamDateOf(new Date())
  const [digits, setDigits] = useState(String(Math.abs(fund.openingBalance)))
  const isOnline = useOnlineStatus()
  const [isNegative, setIsNegative] = useState(fund.openingBalance < 0)
  const [startDate, setStartDate] = useState(fund.startDate)
  const [amountError, setAmountError] = useState('')
  const [dateError, setDateError] = useState('')
  const refresh = useRefreshFundEntries()
  const save = useMutation({
    mutationFn: (request: OpeningRequest) =>
      cashbookApi.setOpening(fund.id, request.openingBalance, request.startDate),
    onSuccess: async () => {
      await refresh()
      onClose()
    },
  })

  return (
    <Sheet title={`Số dư ban đầu: ${fund.name}`} onClose={onClose}>
      <form
        className="form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          const amount = Number(digits === '' ? '0' : digits)
          const nextAmountError = amount > maxCashbookAmount ? 'Tối đa 999.999.999.999đ' : ''
          const nextDateError = dateErrorOf(startDate, today)
          showFieldErrorsInForm(event.currentTarget, () => {
            setAmountError(nextAmountError)
            setDateError(nextDateError)
          })
          if (nextAmountError !== '' || nextDateError !== '') {
            return
          }
          save.mutate({ openingBalance: isNegative ? -amount : amount, startDate })
        }}
      >
        <p className="cashbook-warning">
          Sửa số dư ban đầu thì mọi số dư từ ngày bắt đầu trở đi sẽ thay đổi.
        </p>
        <RequiredField id="opening-balance" label="Số dư ban đầu" error={amountError}>
          {(describedBy) => (
            <MoneyInput
              id="opening-balance"
              value={digits}
              describedBy={describedBy}
              isRequired
              isInvalid={amountError !== ''}
              onChange={setDigits}
            />
          )}
        </RequiredField>
        <label className="switch">
          <input
            type="checkbox"
            checked={isNegative}
            onChange={(event) => {
              setIsNegative(event.target.checked)
            }}
          />
          Số âm (quỹ đang thiếu tiền)
        </label>
        <RequiredField id="opening-start-date" label="Ngày bắt đầu" error={dateError}>
          {(describedBy) => (
            <input
              id="opening-start-date"
              className="text-input"
              type="date"
              max={today}
              value={startDate}
              aria-describedby={describedBy}
              aria-required
              aria-invalid={dateError !== ''}
              onChange={(event) => {
                setStartDate(event.target.value)
              }}
            />
          )}
        </RequiredField>
        {save.error && (
          <p className="form-error" role="alert">
            {errorMessageOf(save.error)}
          </p>
        )}
        <OfflineSaveNote isOnline={isOnline} />
        <div className="sheet-actions">
          <button type="button" className="button" disabled={save.isPending} onClick={onClose}>
            Đóng
          </button>
          <button type="submit" className="button-primary" disabled={!isOnline || save.isPending}>
            {save.isPending ? 'Đang lưu...' : 'Lưu'}
          </button>
        </div>
      </form>
    </Sheet>
  )
}

function dateErrorOf(startDate: string, today: string): string {
  if (startDate === '') {
    return 'Chọn ngày bắt đầu'
  }
  return startDate > today ? 'Ngày bắt đầu không được ở tương lai' : ''
}
