import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router'
import { formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { rentalApi, type Room, type RoomStatus } from '../rentalApi'
import { choicesOf, roomStatusLabels } from '../rentalLabels'
import { StatusTag, type TagTone } from '../StatusTag'
import { rentalQueryKeys } from '../useRental'
import { PropertyPageHeader } from './PropertyPageHeader'
import { usePropertyScope } from './usePropertyScope'

const statusTones: Readonly<Record<RoomStatus, TagTone>> = {
  VACANT: 'idle',
  OCCUPIED: 'ok',
  UNDER_REPAIR: 'warn',
}

// Thứ tự ở dòng tóm tắt của bản thiết kế PM02
const summaryStatuses: readonly RoomStatus[] = ['OCCUPIED', 'VACANT', 'UNDER_REPAIR']

/** PM02: các phòng của khu, lọc theo trạng thái (PF01). Tên khách, còn nợ có khi làm xong hợp đồng, hoá đơn. */
export function RoomsPage() {
  const { property, canWrite } = usePropertyScope()
  const [notice] = useNoticeFromPreviousPage()
  const query = useQuery({
    queryKey: rentalQueryKeys.rooms(property.id),
    queryFn: ({ signal }) => rentalApi.listRooms(property.id, signal),
  })
  const rooms = query.data

  return (
    <div className="rental-page">
      <PropertyPageHeader
        title="Phòng"
        summary={rooms && `${String(rooms.length)} phòng`}
        wideSummary={rooms && statusSummaryOf(rooms)}
        actions={
          canWrite && (
            <Link className="button-primary" to="new" aria-label="Thêm phòng">
              <span>
                + Thêm<span className="wide-only"> phòng</span>
              </span>
            </Link>
          )
        }
      />
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(query, (data) => data.length === 0)}
        emptyMessage="Khu chưa có phòng nào"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(data) => <RoomList rooms={data} />}
      </ScreenStateView>
    </div>
  )
}

function countOf(rooms: readonly Room[], status: RoomStatus): number {
  return rooms.filter((room) => room.status === status).length
}

function statusSummaryOf(rooms: readonly Room[]): string {
  return summaryStatuses
    .map(
      (status) =>
        ` · ${String(countOf(rooms, status))} ${roomStatusLabels[status].toLocaleLowerCase('vi')}`,
    )
    .join('')
}

function RoomList({ rooms }: { rooms: readonly Room[] }) {
  const [status, setStatus] = useState<RoomStatus | null>(null)
  const shownRooms = status === null ? rooms : rooms.filter((room) => room.status === status)
  const filters = [
    { value: null, label: 'Tất cả', count: rooms.length },
    ...choicesOf(roomStatusLabels).map(({ value, label }) => ({
      value,
      label,
      count: countOf(rooms, value),
    })),
  ]

  return (
    <>
      <div className="filter-buttons rental-chips" role="group" aria-label="Lọc theo trạng thái">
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
            {filter.label} {filter.count}
          </button>
        ))}
      </div>
      {shownRooms.length === 0 ? (
        <p>Không có phòng nào ở trạng thái này.</p>
      ) : (
        <ul className="rental-rows room-list">
          {shownRooms.map((room) => (
            <li key={room.id}>
              <Link
                className={`rental-row room-row ${room.status === 'OCCUPIED' ? '' : 'room-row-empty'}`}
                to={String(room.id)}
              >
                <span className="room-code">
                  <span className="visually-hidden">Phòng </span>
                  {room.code}
                </span>
                <span className="rental-row-text">
                  <span>
                    {formatMoney(room.rent)}/<wbr />
                    tháng
                  </span>
                  <span className="note">Tối đa {room.maxOccupants} người</span>
                </span>
                <StatusTag tone={statusTones[room.status]}>
                  {roomStatusLabels[room.status]}
                </StatusTag>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </>
  )
}
