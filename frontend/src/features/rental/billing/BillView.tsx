import { DeleteRentalItem } from '../DeleteRentalItem'
import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router'
import { formatDateTime } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { CancelReasonSheet } from '../../../shared/sheet/CancelReasonSheet'
import { useSession } from '../../auth/session'
import { canDeleteUsedItems } from '../../auth/userRole'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type BillDetail } from '../rentalApi'
import { bareRoomCode } from '../rentalLabels'
import { rentalPaths } from '../rentalPaths'
import { useRefreshRental } from '../useRental'
import { AdjustmentsSheet } from './AdjustmentsSheet'
import { billRowsOf } from './billLines'
import './billing.css'
import { CollectRentSheet } from './CollectRentSheet'
import { ShareBill } from './ShareBill'

/** Các khoản của một hoá đơn và việc làm được; dùng cho trang PM10 và khung bên phải ở PM09. */
export function BillView({ bill }: { bill: BillDetail }) {
  const { property, canWrite } = usePropertyScope()
  const { user } = useSession()
  const [openSheet, setOpenSheet] = useState<'COLLECT' | 'ADJUSTMENTS' | 'CANCEL' | null>(null)
  const [notice, setNotice] = useState('')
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
      <p className="form-success" role="status">
        {notice}
      </p>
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
        {!isCancelled && (
          <>
            {bill.depositDeducted > 0 && (
              <div>
                <dt>Trừ cọc</dt>
                <dd>{formatMoney(bill.depositDeducted)}</dd>
              </div>
            )}
            <div>
              <dt>Đã thu</dt>
              <dd>{formatMoney(bill.paidAmount - bill.depositDeducted)}</dd>
            </div>
            <div className="bill-total">
              <dt>Còn nợ</dt>
              <dd className={bill.debtAmount > 0 ? 'bill-debt' : undefined}>
                {formatMoney(bill.debtAmount)}
              </dd>
            </div>
            {bill.previousDebt > 0 && (
              <div>
                <dt>
                  Nợ các tháng trước
                  <span className="note">Không cộng vào tổng hoá đơn này</span>
                </dt>
                <dd className="bill-debt">{formatMoney(bill.previousDebt)}</dd>
              </div>
            )}
          </>
        )}
      </dl>
      <p className="note">
        Tạo {formatDateTime(bill.createdAt)} bởi {bill.createdByName}.
      </p>
      {!isCancelled && canWrite && (
        <div className="bill-actions">
          <button
            type="button"
            className="button"
            onClick={() => {
              setOpenSheet('ADJUSTMENTS')
            }}
          >
            Khoản cộng, trừ
          </button>
          {bill.debtAmount > 0 && (
            <button
              type="button"
              className="button-primary bill-collect"
              onClick={() => {
                setOpenSheet('COLLECT')
              }}
            >
              Thu tiền
            </button>
          )}
        </div>
      )}
      {!isCancelled && <ShareBill bill={bill} />}
      {/* Đặt cuối, xa nút Thu tiền để không bấm nhầm (mục 8.3) */}
      {!isCancelled && canWrite && bill.paidAmount === 0 && !bill.isLeaseEnded && (
        <button
          type="button"
          className="button button-danger bill-cancel"
          onClick={() => {
            setOpenSheet('CANCEL')
          }}
        >
          Huỷ hoá đơn
        </button>
      )}
      {!isCancelled && canWrite && <CancelHint bill={bill} />}
      {/* Khách đã trả phòng thì máy chủ không cho xoá (PF26); CancelHint đã chỉ cách Huỷ trả phòng */}
      {canDeleteUsedItems(user.role) && !bill.isLeaseEnded && (
        <DeleteRentalItem
          kind="BILL"
          entityId={bill.id}
          label="Xoá hoá đơn"
          name={bill.code}
          nextPath={rentalPaths.bills(property.id, bill.period)}
        />
      )}
      {openSheet === 'COLLECT' && (
        <CollectRentSheet
          leaseId={bill.leaseId}
          roomCode={bill.roomCode}
          debt={bill.leaseDebt}
          onClose={closeSheet}
          onSaved={setNotice}
        />
      )}
      {openSheet === 'ADJUSTMENTS' && <AdjustmentsSheet bill={bill} onClose={closeSheet} />}
      {openSheet === 'CANCEL' && <CancelBillSheet bill={bill} onClose={closeSheet} />}
    </div>
  )
}

/** Vì sao không có nút Huỷ hoá đơn (17.5 quy tắc 15). */
function CancelHint({ bill }: { bill: BillDetail }) {
  const { property } = usePropertyScope()
  if (bill.isLeaseEnded) {
    return (
      <p className="note">
        {bill.isFinal ? 'Đây là hoá đơn cuối lúc trả phòng.' : 'Khách đã trả phòng.'} Muốn huỷ thì
        vào{' '}
        <Link className="room-link" to={rentalPaths.room(property.id, bill.roomId)}>
          phòng {bareRoomCode(bill.roomCode)}
        </Link>{' '}
        bấm Huỷ trả phòng.
      </p>
    )
  }
  return (
    bill.paidAmount > 0 && (
      <p className="note">
        Muốn huỷ hoá đơn thì huỷ phiếu thu ở{' '}
        <Link className="room-link" to={rentalPaths.cashbook(property.id)}>
          Sổ quỹ
        </Link>{' '}
        trước.
      </p>
    )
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
        Hoá đơn {bill.code} phòng {bareRoomCode(bill.roomCode)} sẽ bị huỷ, vẫn giữ lại để tra cứu.
        Chỉ số đã chốt còn nguyên: vào Chốt chỉ số để sửa và tạo lại hoá đơn.
      </p>
    </CancelReasonSheet>
  )
}
