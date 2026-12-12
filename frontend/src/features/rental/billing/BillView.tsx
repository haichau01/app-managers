import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { formatDateTime } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { CancelReasonSheet } from '../../../shared/sheet/CancelReasonSheet'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type BillDetail } from '../rentalApi'
import { useRefreshRental } from '../useRental'
import { AdjustmentsSheet } from './AdjustmentsSheet'
import { billRowsOf } from './billLines'
import './billing.css'

/** Các khoản của một hoá đơn và việc làm được; dùng cho trang PM10 và khung bên phải ở PM09. */
export function BillView({ bill }: { bill: BillDetail }) {
  const { canWrite } = usePropertyScope()
  const [openSheet, setOpenSheet] = useState<'ADJUSTMENTS' | 'CANCEL' | null>(null)
  const isCancelled = bill.status === 'CANCELLED'
  const closeSheet = () => {
    setOpenSheet(null)
  }

  return (
    <div className="bill-view">
      {isCancelled && (
        <p className="rental-warning" role="status">
          Hoá đơn đã huỷ
          {bill.cancelledAt !== null &&
            ` lúc ${formatDateTime(bill.cancelledAt)} bởi ${bill.cancelledByName ?? ''}`}
          . Lý do: {bill.cancelReason}
        </p>
      )}
      <dl className="rental-lines bill-lines">
        {billRowsOf(bill).map((row, index) => (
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
          <dt>Tổng</dt>
          <dd>{formatMoney(bill.totalAmount)}</dd>
        </div>
      </dl>
      <p className="note">
        Tạo {formatDateTime(bill.createdAt)} bởi {bill.createdByName}.
      </p>
      {!isCancelled && canWrite && (
        <div className="bill-actions">
          <button
            type="button"
            className="button bill-cancel"
            onClick={() => {
              setOpenSheet('CANCEL')
            }}
          >
            Huỷ hoá đơn
          </button>
          <button
            type="button"
            className="button"
            onClick={() => {
              setOpenSheet('ADJUSTMENTS')
            }}
          >
            Khoản cộng, trừ
          </button>
        </div>
      )}
      {openSheet === 'ADJUSTMENTS' && <AdjustmentsSheet bill={bill} onClose={closeSheet} />}
      {openSheet === 'CANCEL' && <CancelBillSheet bill={bill} onClose={closeSheet} />}
    </div>
  )
}

function CancelBillSheet({ bill, onClose }: { bill: BillDetail; onClose: () => void }) {
  const { property } = usePropertyScope()
  const refresh = useRefreshRental()
  const cancel = useMutation({
    mutationFn: (reason: string) => rentalApi.cancelBill(property.id, bill.id, reason),
    onSuccess: async () => {
      await refresh()
      onClose()
    },
  })

  return (
    <CancelReasonSheet
      title="Huỷ hoá đơn"
      isPending={cancel.isPending}
      error={cancel.error}
      onConfirm={(reason) => {
        cancel.mutate(reason)
      }}
      onClose={onClose}
    >
      <p>
        Hoá đơn {bill.code} phòng {bill.roomCode} sẽ bị huỷ, vẫn giữ lại để tra cứu. Chỉ số đã chốt
        còn nguyên: vào Chốt chỉ số để sửa và tạo lại hoá đơn.
      </p>
    </CancelReasonSheet>
  )
}
