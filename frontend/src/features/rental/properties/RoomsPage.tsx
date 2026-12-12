import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router'
import { formatMoney } from '../../../shared/format/money'
import { PageHeading } from '../../../shared/PageHeading'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { rentalApi, type Room, type RoomStatus } from '../rentalApi'
import { choicesOf, roomStatusLabels } from '../rentalLabels'
import { rentalQueryKeys } from '../useRental'
import { usePropertyScope } from './usePropertyScope'

const statusTones: Readonly<Record<RoomStatus, string>> = {
  VACANT: 'success',
  OCCUPIED: 'primary',
  UNDER_REPAIR: 'warning',
}

/** PM02: các phòng của khu, lọc theo trạng thái (PF01). */
export function RoomsPage() {
  const { property, canWrite } = usePropertyScope()
  const [notice] = useNoticeFromPreviousPage()
  const query = useQuery({
    queryKey: rentalQueryKeys.rooms(property.id),
    queryFn: ({ signal }) => rentalApi.listRooms(property.id, signal),
  })

  return (
    <div className="rental-page">
      <PageHeading title="Phòng" />
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(query, (rooms) => rooms.length === 0)}
        emptyMessage="Khu chưa có phòng nào"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(rooms) => <RoomList rooms={rooms} />}
      </ScreenStateView>
      {canWrite && (
        <Link className="button-primary full-width sticky-action" to="new">
          Thêm phòng
        </Link>
      )}
    </div>
  )
}

function RoomList({ rooms }: { rooms: readonly Room[] }) {
  const [status, setStatus] = useState<RoomStatus | null>(null)
  const shownRooms = status === null ? rooms : rooms.filter((room) => room.status === status)
  const filters = [
    { value: null, label: 'Tất cả', count: rooms.length },
    ...choicesOf(roomStatusLabels).map(({ value, label }) => ({
      value,
      label,
      count: rooms.filter((room) => room.status === value).length,
    })),
  ]

  return (
    <>
      <div className="filter-buttons" role="group" aria-label="Lọc theo trạng thái">
        {filters.map((filter) => (
          <button
            key={filter.label}
            type="button"
            className="filter-button"
            aria-pressed={filter.value === status}
            onClick={() => {
              setStatus(filter.value)
            }}
          >
            {filter.label} ({filter.count})
          </button>
        ))}
      </div>
      {shownRooms.length === 0 ? (
        <p>Không có phòng nào ở trạng thái này.</p>
      ) : (
        <ul className="rental-cards">
          {shownRooms.map((room) => (
            <li key={room.id}>
              <Link className="rental-card" to={String(room.id)}>
                <span className="rental-card-header">
                  <span className="rental-card-title">Phòng {room.code}</span>
                  <span className={`rental-status rental-status-${statusTones[room.status]}`}>
                    {roomStatusLabels[room.status]}
                  </span>
                </span>
                <span className="note">
                  {formatMoney(room.rent)}/tháng · tối đa {room.maxOccupants} người
                </span>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </>
  )
}
