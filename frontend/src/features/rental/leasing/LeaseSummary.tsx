import { formatMoney } from '../../../shared/format/money'
import type { Fund } from '../rentalApi'
import type { LeaseValues } from './leaseForm'

interface LeaseSummaryProps {
  values: LeaseValues
  /** Số cọc nhận lúc cho thuê. */
  depositReceived: number
  depositFund: Fund | undefined
}

/** Tóm tắt của PM07 ở máy tính; điện thoại chỉ cần câu dặn. Chỉ để xem trước, chưa ghi gì. */
export function LeaseSummary({ values, depositReceived, depositFund }: LeaseSummaryProps) {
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
          <div>
            <dt>Tiền phòng mỗi tháng</dt>
            <dd>{formatMoney(Number(values.rent))}</dd>
          </div>
        </dl>
      </div>
      <p className="lease-note">
        Tiền phòng luôn tính đủ 1 tháng, vào giữa tháng cũng vậy. Tiền cọc vào quỹ, không tính doanh
        thu.
      </p>
    </>
  )
}
