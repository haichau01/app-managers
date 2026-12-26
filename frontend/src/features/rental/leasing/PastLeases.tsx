import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router'
import { formatDate } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { CancelReasonSheet } from '../../../shared/sheet/CancelReasonSheet'
import { BillDebtTag } from '../billing/BillDebtTag'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type PastLease, type RoomDetail } from '../rentalApi'
import { roomName } from '../rentalLabels'
import { rentalPaths } from '../rentalPaths'
import { useRefreshRental } from '../useRental'

/** Lịch sử thuê của phòng (PM03); bấm một dòng để xem hoá đơn cuối. */
export function PastLeases({ room }: { room: RoomDetail }) {
  const { property, canWrite } = usePropertyScope()
  const [isCancelling, setIsCancelling] = useState(false)
  const [latest] = room.pastLeases
  if (latest === undefined) {
    return null
  }

  return (
    <section className="room-section room-section-past">
      <h2>Đã trả phòng</h2>
      <ul className="rental-rows">
        {room.pastLeases.map((lease) => (
          <li key={lease.id}>
            <Link
              className="rental-row bill-row"
              to={rentalPaths.bill(property.id, lease.finalBillId)}
            >
              <span className="rental-row-text">
                <span>{lease.mainTenantName}</span>
                <span className="note">
                  {formatDate(lease.startDate)} – {formatDate(lease.moveOutDate)}
                  {lease.depositHeld > 0 && ` · còn giữ cọc ${formatMoney(lease.depositHeld)}`}
                </span>
              </span>
              <BillDebtTag debtAmount={lease.debtAmount} />
            </Link>
          </li>
        ))}
      </ul>
      {/* Phòng đã có hợp đồng mới thì không huỷ được nữa (17.5 quy tắc 21) */}
      {canWrite && room.currentLease === null && (
        <button
          type="button"
          className="button move-out-cancel"
          onClick={() => {
            setIsCancelling(true)
          }}
        >
          Huỷ trả phòng
        </button>
      )}
      {isCancelling && (
        <CancelMoveOutSheet
          roomCode={room.code}
          lease={latest}
          onClose={() => {
            setIsCancelling(false)
          }}
        />
      )}
    </section>
  )
}

interface CancelMoveOutSheetProps {
  roomCode: string
  lease: PastLease
  onClose: () => void
}

function CancelMoveOutSheet({ roomCode, lease, onClose }: CancelMoveOutSheetProps) {
  const { property } = usePropertyScope()
  const refresh = useRefreshRental()
  const cancel = useMutation({
    mutationFn: (reason: string) => rentalApi.cancelMoveOut(property.id, lease.id, reason),
    onSuccess: async () => {
      onClose()
      await refresh()
    },
  })

  return (
    <CancelReasonSheet
      title="Huỷ trả phòng"
      isPending={cancel.isPending}
      error={cancel.error}
      onConfirm={(reason) => {
        cancel.mutate(reason)
      }}
      onClose={onClose}
    >
      <p>
        {roomName(roomCode)} trở lại đang cho {lease.mainTenantName} thuê. Hoá đơn cuối và phần trừ
        cọc bị huỷ, chỉ số cuối không còn tính. Tháng trả phòng đã có hoá đơn từ trước thì hoá đơn
        đó có hiệu lực trở lại, phiếu trả lại tiền phòng huỷ cùng lúc.
      </p>
      <p>Đã chi trả cọc thì huỷ phiếu chi đó ở Sổ quỹ trước.</p>
    </CancelReasonSheet>
  )
}
