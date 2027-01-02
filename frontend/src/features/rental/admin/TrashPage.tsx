import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { ApiError } from '../../../shared/api/ApiError'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { ConfirmCodeField } from '../../../shared/ConfirmCodeField'
import { DeleteWithConfirm } from '../../../shared/DeleteWithConfirm'
import { formatDateTime } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { RestoreButton } from '../../../shared/RestoreButton'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { formatPeriod } from '../billing/billingPeriod'
import { rentalApi, type DeletedBill, type DeletedProperty, type DeletedRoom } from '../rentalApi'
import { roomName } from '../rentalLabels'
import { SectionHeading } from '../RentalSections'
import { rentalQueryKeys, useRefreshRental } from '../useRental'

/** PM14, mục Thùng rác: khôi phục nhà trọ, phòng, hoá đơn đã xoá (PF24–PF26). */
export function TrashPage() {
  const refresh = useRefreshRental()
  const [notice, setNotice] = useState('')
  const query = useQuery({
    queryKey: rentalQueryKeys.trash,
    queryFn: ({ signal }) => rentalApi.getTrash(signal),
  })

  async function finish(message: string) {
    setNotice(message)
    await refresh()
  }

  return (
    <>
      <SectionHeading title="Thùng rác" />
      <p className="note">
        Nhà trọ nằm đây 30 ngày rồi tự xoá hẳn. Hoá đơn khôi phục được trong 30 ngày. Phòng đã từng
        cho thuê thì giữ mãi, khôi phục lúc nào cũng được.
      </p>
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(
          query,
          ({ properties, rooms, bills }) =>
            properties.length === 0 && rooms.length === 0 && bills.length === 0,
        )}
        emptyMessage="Thùng rác trống"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {({ properties, rooms, bills }) => (
          <ul className="rental-cards rental-form">
            {properties.map((property) => (
              <li key={`property-${String(property.id)}`}>
                <PropertyCard property={property} onDone={finish} />
              </li>
            ))}
            {bills.map((bill) => (
              <li key={`bill-${String(bill.id)}`}>
                <BillCard bill={bill} onDone={finish} />
              </li>
            ))}
            {rooms.map((room) => (
              <li key={`room-${String(room.id)}`}>
                <RoomCard room={room} onDone={finish} />
              </li>
            ))}
          </ul>
        )}
      </ScreenStateView>
    </>
  )
}

type OnDone = (notice: string) => Promise<void>

function PropertyCard({ property, onDone }: { property: DeletedProperty; onDone: OnDone }) {
  const [confirmedCode, setConfirmedCode] = useState('')

  return (
    <article className="rental-card" aria-label={property.name}>
      <div>
        <strong>{property.name}</strong> <span className="rental-muted">· {property.code}</span>
        <p className="note">
          {property.deletedByName} xoá lúc {formatDateTime(property.deletedAt)}. Tự xoá hẳn sau{' '}
          {formatDateTime(property.permanentlyDeletedAt)}.
        </p>
      </div>
      <RestoreButton
        name={property.name}
        restore={() => rentalApi.restoreProperty(property.id)}
        errorMessageOf={errorMessageOf}
        onRestored={() => onDone(`Đã khôi phục ${property.name}.`)}
      />
      <DeleteWithConfirm
        buttonLabel="Xoá hẳn"
        question={
          <>
            Xoá hẳn <strong>{property.name}</strong> cùng phòng, khách thuê, ảnh CCCD, hợp đồng, hoá
            đơn, sổ quỹ? Không khôi phục được nữa.
          </>
        }
        confirmField={
          <ConfirmCodeField
            code={property.code}
            value={confirmedCode}
            onChange={setConfirmedCode}
          />
        }
        remove={() => rentalApi.deletePropertyPermanently(property.id, confirmedCode)}
        errorMessageOf={errorMessageOf}
        onAsk={() => {
          setConfirmedCode('')
        }}
        onDeleted={() => onDone(`Đã xoá hẳn ${property.name}.`)}
      />
    </article>
  )
}

function BillCard({ bill, onDone }: { bill: DeletedBill; onDone: OnDone }) {
  return (
    <article className="rental-card" aria-label={bill.code}>
      <div>
        <strong>{bill.code}</strong>{' '}
        <span className="rental-muted">
          · {roomName(bill.roomCode)}, {bill.propertyName}
        </span>
        <p className="note">
          Hoá đơn tháng {formatPeriod(bill.period)}, {formatMoney(bill.totalAmount)}.{' '}
          {bill.deletedByName} xoá lúc {formatDateTime(bill.deletedAt)}. Khôi phục được đến{' '}
          {formatDateTime(bill.restorableUntil)}.
        </p>
      </div>
      <RestoreButton
        name={bill.code}
        restore={() => rentalApi.restoreBill(bill.propertyId, bill.id)}
        errorMessageOf={errorMessageOf}
        onRestored={() => onDone(`Đã khôi phục ${bill.code}.`)}
      />
    </article>
  )
}

function RoomCard({ room, onDone }: { room: DeletedRoom; onDone: OnDone }) {
  const name = `Phòng ${room.code}`

  return (
    <article className="rental-card" aria-label={`${name}, ${room.propertyName}`}>
      <div>
        <strong>{name}</strong> <span className="rental-muted">· {room.propertyName}</span>
        <p className="note">Xoá lúc {formatDateTime(room.deletedAt)}.</p>
      </div>
      <RestoreButton
        name={`${name}, ${room.propertyName}`}
        restore={() => rentalApi.restoreRoom(room.propertyId, room.id)}
        errorMessageOf={(error) =>
          error instanceof ApiError && error.code === 'ROOM_CODE_TAKEN'
            ? `Số phòng ${room.code} đang dùng cho phòng khác. Đổi số phòng kia rồi khôi phục lại.`
            : errorMessageOf(error)
        }
        onRestored={() => onDone(`Đã khôi phục ${name}, ${room.propertyName}.`)}
      />
    </article>
  )
}
