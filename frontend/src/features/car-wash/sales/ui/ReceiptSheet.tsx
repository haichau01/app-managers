import { useMutation } from '@tanstack/react-query'
import { shareText } from '../../../../shared/shareText'
import { Sheet } from '../../../../shared/sheet/Sheet'
import { receiptText, type Receipt, type ReceiptRow } from './receipt'

/** Xem trước hoá đơn rửa xe như khách sẽ thấy, và gửi cho khách (M06, M09). */
export function ReceiptSheet({ receipt, onClose }: { receipt: Receipt; onClose: () => void }) {
  const share = useMutation({ mutationFn: () => shareText(receiptText(receipt)) })

  return (
    <Sheet title="Xem trước hoá đơn" onClose={onClose}>
      <div className="receipt">
        <p className="receipt-title">{receipt.title}</p>
        <p className="note">{receipt.contact}</p>
        <dl className="cart-totals">
          <ReceiptRows rows={receipt.lines} />
          <ReceiptRows rows={receipt.totals} />
          <div className="cart-amount-due">
            <dt>Khách phải trả</dt>
            <dd className="amount">{receipt.amountDue}</dd>
          </div>
          <ReceiptRows rows={receipt.payments} />
        </dl>
      </div>
      <button
        type="button"
        className="button full-width"
        disabled={share.isPending}
        onClick={() => {
          share.mutate()
        }}
      >
        Gửi cho khách
      </button>
      <p className="form-success" role="status">
        {share.data === 'COPIED' && 'Đã chép nội dung hoá đơn. Mở Zalo rồi dán để gửi.'}
      </p>
      {share.isError && (
        <p className="form-error" role="alert">
          Máy không cho chép nội dung. Thử lại bằng điện thoại.
        </p>
      )}
    </Sheet>
  )
}

function ReceiptRows({ rows }: { rows: readonly ReceiptRow[] }) {
  return rows.map((row, index) => (
    // Một hàng hoá có thể có hai dòng (F08)
    <div key={`${String(index)}-${row.label}`}>
      <dt>
        {row.label}
        {row.note !== undefined && <span className="note receipt-note">{row.note}</span>}
      </dt>
      <dd className="amount">{row.amount}</dd>
    </div>
  ))
}
