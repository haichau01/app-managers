import type { ReactNode } from 'react'
import { formatMoney } from '../../../shared/format/money'
import type { BalanceSummary } from './cashbookApi'

interface BalanceViewProps {
  balance: BalanceSummary
  /** Nằm cuối khung, như Xem chi tiết của M12. */
  children?: ReactNode
}

/** Đầu kỳ, tổng thu, tổng chi, cuối kỳ (M12, M13); cuối kỳ âm thì chữ đỏ kèm lời nhắc. */
export function BalanceView({ balance, children }: BalanceViewProps) {
  const isNegative = balance.closing < 0
  return (
    <div className="cashbook-balance">
      <dl className="cashbook-balance-rows">
        <div>
          <dt>Đầu kỳ</dt>
          <dd className="amount">{formatMoney(balance.opening)}</dd>
        </div>
        <div>
          <dt>Tổng thu</dt>
          <dd className="amount positive-amount">{signed('+', balance.totalIn)}</dd>
        </div>
        <div>
          <dt>Tổng chi</dt>
          <dd className="amount">{signed('−', balance.totalOut)}</dd>
        </div>
        <div className="cashbook-closing">
          <dt>Cuối kỳ</dt>
          <dd className={isNegative ? 'amount negative-amount' : 'amount'}>
            {formatMoney(balance.closing)}
          </dd>
        </div>
      </dl>
      {/* 6.1 quy tắc 16: số dư ban đầu nằm trong đầu kỳ, không nằm trong tổng thu */}
      {balance.hasStartDateInPeriod && (
        <p className="note">Đầu kỳ đã gồm số dư ban đầu của quỹ bắt đầu trong kỳ này.</p>
      )}
      {isNegative && <p className="field-error">Quỹ đang âm, hãy kiểm tra phiếu.</p>}
      {children}
    </div>
  )
}

/** Số thu ghi +, số chi ghi −; 0đ thì không có dấu. */
function signed(sign: '+' | '−', amount: number): string {
  return amount === 0 ? formatMoney(amount) : `${sign}${formatMoney(amount)}`
}
