import { formatMoney } from '../../../shared/format/money'
import { billRowsOf } from '../billing/billLines'
import '../billing/billing.css'
import type { MoveOutPreview } from '../rentalApi'

/** Quyết toán lúc trả phòng (PM11): mọi số do máy chủ tính, app chỉ hiện. */
export function MoveOutSummary({ preview, period }: { preview: MoveOutPreview; period: string }) {
  return (
    <dl className="rental-lines bill-lines">
      {billRowsOf({ lines: preview.lines, period }).map((row, index) => (
        // Hai khoản cộng có thể trùng tên
        <div key={`${String(index)}-${row.label}`}>
          <dt>
            {row.label}
            <span className="note">{row.note}</span>
          </dt>
          <dd>{formatMoney(row.amount)}</dd>
        </div>
      ))}
      <div className="bill-total">
        <dt>Hoá đơn cuối</dt>
        <dd>{formatMoney(preview.billTotal)}</dd>
      </div>
      {preview.billPaid > 0 && (
        <div>
          <dt>Đã thu của tháng này</dt>
          <dd>{formatMoney(-preview.billPaid)}</dd>
        </div>
      )}
      {preview.previousDebt > 0 && (
        <div>
          <dt>Nợ các tháng trước</dt>
          <dd className="bill-debt">{formatMoney(preview.previousDebt)}</dd>
        </div>
      )}
      <div>
        <dt>Trừ vào cọc {formatMoney(preview.depositHeld)}</dt>
        <dd>{formatMoney(-preview.depositDeducted)}</dd>
      </div>
      {preview.remainingDebt > 0 && (
        <div className="bill-total">
          <dt>Khách còn nợ</dt>
          <dd className="bill-debt">{formatMoney(preview.remainingDebt)}</dd>
        </div>
      )}
      {/* Nợ tháng trước quá cọc mà tháng này thu dư thì có cả hai dòng */}
      {(preview.refundAmount > 0 || preview.remainingDebt === 0) && (
        <div className="bill-total">
          <dt>
            Trả lại khách
            {preview.rentRefund > 0 && (
              <span className="note">
                Tiền cọc {formatMoney(preview.refundAmount - preview.rentRefund)} · tiền phòng thu
                dư {formatMoney(preview.rentRefund)}
              </span>
            )}
          </dt>
          <dd className="move-out-refund">{formatMoney(preview.refundAmount)}</dd>
        </div>
      )}
    </dl>
  )
}
