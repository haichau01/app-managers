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
      <div className="bill-total">
        {preview.remainingDebt > 0 ? (
          <>
            <dt>Khách còn nợ</dt>
            <dd className="bill-debt">{formatMoney(preview.remainingDebt)}</dd>
          </>
        ) : (
          <>
            <dt>Trả lại khách</dt>
            <dd className="move-out-refund">{formatMoney(preview.refundAmount)}</dd>
          </>
        )}
      </div>
    </dl>
  )
}
