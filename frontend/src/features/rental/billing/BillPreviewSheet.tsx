import { formatMoney } from '../../../shared/format/money'
import { Sheet } from '../../../shared/sheet/Sheet'
import type { BillPreview } from '../rentalApi'
import { roomName } from '../rentalLabels'
import { formatPeriod } from './billingPeriod'
import { billRowsOf } from './billLines'

interface BillPreviewSheetProps {
  period: string
  previews: readonly BillPreview[]
  onCreate: () => void
  onClose: () => void
}

/** Xem trước các hoá đơn sắp tạo, do máy chủ tính, chưa ghi gì (PM08). */
export function BillPreviewSheet({ period, previews, onCreate, onClose }: BillPreviewSheetProps) {
  const total = previews.reduce((sum, preview) => sum + preview.totalAmount, 0)

  return (
    <Sheet title={`Xem trước hoá đơn tháng ${formatPeriod(period)}`} onClose={onClose}>
      <ul className="bill-preview-list">
        {previews.map((preview) => (
          <li key={preview.leaseId}>
            <h3>{roomName(preview.roomCode)}</h3>
            <dl className="rental-lines">
              {billRowsOf({ lines: preview.lines, period }).map((row) => (
                <div key={row.label}>
                  <dt>
                    {row.label} <span className="note">{row.note}</span>
                  </dt>
                  <dd>{formatMoney(row.amount)}</dd>
                </div>
              ))}
              <div className="bill-total">
                <dt>Tổng</dt>
                <dd>{formatMoney(preview.totalAmount)}</dd>
              </div>
            </dl>
          </li>
        ))}
      </ul>
      {previews.length > 1 && (
        <p>
          Cộng {previews.length} phòng: <strong>{formatMoney(total)}</strong>
        </p>
      )}
      <button
        type="button"
        className="button-primary full-width sticky-action"
        onClick={() => {
          onClose()
          onCreate()
        }}
      >
        Tạo {previews.length} hoá đơn
      </button>
    </Sheet>
  )
}
