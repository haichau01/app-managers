import { useMutation } from '@tanstack/react-query'
import { useRef, useState } from 'react'
import { useNavigate } from 'react-router'
import { formatMoney } from '../../../shared/format/money'
import { CancelReasonSheet } from '../../../shared/sheet/CancelReasonSheet'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type Lease, type RoomDetail } from '../rentalApi'
import { bareRoomCode, roomName } from '../rentalLabels'
import { rentalPaths } from '../rentalPaths'
import { useRefreshRental } from '../useRental'

interface DeleteLeaseProps {
  room: RoomDetail
  lease: Lease
}

/** Xoá hợp đồng tạo nhầm để tạo lại (17.5 quy tắc 23a). Đặt cuối trang, tách khỏi nút Lưu. */
export function DeleteLease({ room, lease }: DeleteLeaseProps) {
  const [isDeleting, setIsDeleting] = useState(false)

  return (
    <section className="rental-panel rental-form delete-lease">
      <h2>Tạo nhầm hợp đồng?</h2>
      {lease.bills.length > 0 ? (
        <p>
          Hợp đồng đã có hoá đơn nên chưa xoá được. Huỷ hết hoá đơn của hợp đồng trước. Khách dọn đi
          thì dùng Trả phòng.
        </p>
      ) : (
        <>
          <p>Xoá để tạo lại từ đầu. Khách dọn đi thì dùng Trả phòng, không xoá.</p>
          <button
            type="button"
            className="button button-danger"
            onClick={() => {
              setIsDeleting(true)
            }}
          >
            Xoá hợp đồng
          </button>
        </>
      )}
      {isDeleting && (
        <DeleteLeaseSheet
          room={room}
          lease={lease}
          onClose={() => {
            setIsDeleting(false)
          }}
        />
      )}
    </section>
  )
}

function DeleteLeaseSheet({ room, lease, onClose }: DeleteLeaseProps & { onClose: () => void }) {
  const { property } = usePropertyScope()
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const roomCodeRef = useRef<HTMLInputElement>(null)
  const [roomCode, setRoomCode] = useState('')
  const [isRoomCodeWrong, setIsRoomCodeWrong] = useState(false)
  const remove = useMutation({
    mutationFn: (reason: string) => rentalApi.cancelLease(property.id, lease.id, reason),
    onSuccess: async () => {
      // Chuyển trang trước: làm mới trước thì trang này vẽ lại với phòng không còn hợp đồng
      await navigate(rentalPaths.room(property.id, room.id), {
        state: {
          notice: `Đã xoá hợp đồng. ${roomName(room.code)} đang trống.`,
        } satisfies NoticeState,
      })
      await refresh()
    },
  })

  function handleConfirm(reason: string) {
    const isWrong =
      bareRoomCode(roomCode.trim()).toLowerCase() !== bareRoomCode(room.code).toLowerCase()
    setIsRoomCodeWrong(isWrong)
    if (isWrong) {
      roomCodeRef.current?.focus()
    } else {
      remove.mutate(reason)
    }
  }

  return (
    <CancelReasonSheet
      title={`Xoá hợp đồng phòng ${bareRoomCode(room.code)}`}
      verb="xoá"
      isPending={remove.isPending}
      error={remove.error}
      onConfirm={handleConfirm}
      onClose={onClose}
    >
      <ul className="delete-lease-effects">
        <li>Hợp đồng của {lease.mainTenant.fullName} bị xoá, không khôi phục được.</li>
        {lease.depositHeld > 0 && (
          <li>
            Phiếu nhận cọc <strong>{formatMoney(lease.depositHeld)}</strong> bị huỷ, quỹ giảm đúng
            số đó.
          </li>
        )}
        <li>Phòng về Trống. Hồ sơ khách thuê vẫn giữ.</li>
      </ul>
      <div className="field">
        <label className="field-label" htmlFor="delete-lease-room">
          Gõ lại số phòng {bareRoomCode(room.code)} để xác nhận{' '}
          <span className="required-mark" aria-hidden="true">
            *
          </span>
        </label>
        <input
          ref={roomCodeRef}
          id="delete-lease-room"
          className="text-input"
          type="text"
          autoComplete="off"
          value={roomCode}
          aria-required="true"
          aria-invalid={isRoomCodeWrong}
          aria-describedby={isRoomCodeWrong ? 'delete-lease-room-error' : undefined}
          onChange={(event) => {
            setRoomCode(event.target.value)
          }}
        />
        {isRoomCodeWrong && (
          <p id="delete-lease-room-error" className="field-error">
            Số phòng chưa đúng. Gõ {bareRoomCode(room.code)}
          </p>
        )}
      </div>
    </CancelReasonSheet>
  )
}
