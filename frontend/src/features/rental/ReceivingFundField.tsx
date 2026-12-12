import { RequiredField } from '../../shared/form/RequiredField'
import type { Fund } from './rentalApi'

interface ReceivingFundFieldProps {
  label: string
  /** Các quỹ đang dùng của khu. */
  funds: readonly Fund[]
  fund: Fund
  onChange: (fund: Fund) => void
}

/** Nhận cọc, thu tiền phòng bằng Tiền mặt hay Chuyển khoản (PM07, PM10). Khu có nhiều tài khoản thì chọn thêm tài khoản nhận. */
export function ReceivingFundField({ label, funds, fund, onChange }: ReceivingFundFieldProps) {
  const cashFund = funds.find((choice) => choice.kind === 'CASH')
  const bankAccounts = funds.filter((choice) => choice.kind === 'BANK_ACCOUNT')
  const choices = [
    { label: 'Tiền mặt', kind: 'CASH', fund: cashFund },
    { label: 'Chuyển khoản', kind: 'BANK_ACCOUNT', fund: bankAccounts[0] },
  ]

  return (
    <div className="field receiving-fund">
      <span id="receiving-fund-label" className="field-label">
        {label}
      </span>
      <div className="rental-segments" role="group" aria-labelledby="receiving-fund-label">
        {choices.map((choice) => (
          <button
            key={choice.kind}
            type="button"
            aria-pressed={fund.kind === choice.kind}
            disabled={choice.fund === undefined}
            onClick={() => {
              if (choice.fund !== undefined && fund.kind !== choice.kind) {
                onChange(choice.fund)
              }
            }}
          >
            {choice.label}
          </button>
        ))}
      </div>
      {bankAccounts.length === 0 && (
        <p className="note">Khu chưa có tài khoản nhận tiền. Thêm ở Quản trị khu, mục Quỹ.</p>
      )}
      {fund.kind === 'BANK_ACCOUNT' && bankAccounts.length > 1 && (
        <RequiredField id="receiving-bank-account" label="Tài khoản nhận">
          {(describedBy) => (
            <select
              id="receiving-bank-account"
              className="text-input"
              value={String(fund.id)}
              aria-describedby={describedBy}
              aria-required="true"
              onChange={(event) => {
                const chosen = bankAccounts.find(
                  (account) => String(account.id) === event.target.value,
                )
                if (chosen !== undefined) {
                  onChange(chosen)
                }
              }}
            >
              {bankAccounts.map((account) => (
                <option key={account.id} value={String(account.id)}>
                  {account.name}
                </option>
              ))}
            </select>
          )}
        </RequiredField>
      )}
    </div>
  )
}
