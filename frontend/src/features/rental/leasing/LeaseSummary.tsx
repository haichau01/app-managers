import { firstMonthRent, type FirstMonthRent } from '../../../calculations/firstMonthRent'
import { formatMoney } from '../../../shared/format/money'
import type { Fund } from '../rentalApi'
import { formatDayMonth } from './leaseDates'
import type { LeaseValues } from './leaseForm'

interface LeaseSummaryProps {
  values: LeaseValues
  /** Số cọc nhận lúc tạo hợp đồng. */
  depositReceived: number
  depositFund: Fund | undefined
}

/** Tóm tắt của PM07: máy tính là các dòng có tiền, điện thoại gói vào một câu. Chỉ để xem trước, chưa ghi gì. */
export function LeaseSummary({ values, depositReceived, depositFund }: LeaseSummaryProps) {
  const firstMonth = firstMonthOf(values)
  const days =
    firstMonth &&
    `${formatDayMonth(values.startDate)}–${formatDayMonth(firstMonth.lastDate)} = ${String(firstMonth.days)} ngày`

  return (
    <>
      <div className="wide-only">
        <h2>Tóm tắt</h2>
        <dl className="rental-lines">
          <div>
            <dt>
              Nhận cọc{' '}
              {depositReceived > 0 && depositFund !== undefined && (
                <span className="note">vào quỹ {depositFund.name}</span>
              )}
            </dt>
            <dd>{formatMoney(depositReceived)}</dd>
          </div>
          {firstMonth && (
            <div>
              <dt>
                Tiền phòng tháng đầu <span className="note">{days}</span>
              </dt>
              <dd>{formatMoney(firstMonth.amount)}</dd>
            </div>
          )}
        </dl>
      </div>
      <p className="lease-note">
        Tiền phòng tháng đầu tính lẻ ngày
        {firstMonth && (
          <span className="narrow-only">
            : {days} → <strong>{formatMoney(firstMonth.amount)}</strong>
          </span>
        )}
        . Tiền cọc vào quỹ, không tính doanh thu.
      </p>
    </>
  )
}

/** null khi ngày chưa chọn hoặc ngược nhau. */
function firstMonthOf({ rent, startDate, endDate }: LeaseValues): FirstMonthRent | null {
  const hasUsableDates = startDate !== '' && (endDate === '' || endDate >= startDate)
  return hasUsableDates
    ? firstMonthRent(BigInt(rent === '' ? 0 : rent), startDate, endDate === '' ? null : endDate)
    : null
}
