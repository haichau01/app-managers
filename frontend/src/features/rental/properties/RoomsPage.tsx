import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router'
import { formatDate, vietnamDateOf } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { matchesSearch } from '../../../shared/format/search'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { SearchIcon } from '../../../shared/SearchIcon'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { formatDayMonth, isExpiringSoon } from '../leasing/leaseDates'
import { occupancyOf } from '../leasing/tenantLabels'
import { rentalApi, type RoomLeaseSummary, type RoomListItem, type RoomStatus } from '../rentalApi'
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

type RoomFilter = RoomStatus | 'IN_DEBT' | null

// Thứ tự ở dòng tóm tắt của bản thiết kế PM02
const summaryStatuses: readonly RoomStatus[] = ['OCCUPIED', 'VACANT', 'UNDER_REPAIR']

/** PM02: các phòng của khu và khách đang thuê, lọc theo trạng thái và nợ (PF01, PF06). */
export function RoomsPage() {
  const { property, canWrite } = usePropertyScope()
  const [notice] = useNoticeFromPreviousPage()
  const [search, setSearch] = useState('')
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
          <>
            <div className="search-field room-search wide-only">
              <SearchIcon />
              <input
                className="text-input"
                type="search"
                placeholder="Tìm phòng, tên khách"
                aria-label="Tìm phòng, tên khách"
                value={search}
                onChange={(event) => {
                  setSearch(event.target.value)
                }}
              />
            </div>
            {canWrite && (
              <Link className="button-primary" to="new" aria-label="Thêm phòng">
                <span>
                  + Thêm<span className="wide-only"> phòng</span>
                </span>
              </Link>
            )}
          </>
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
        {(data) => <RoomList rooms={data} search={search} />}
      </ScreenStateView>
    </div>
  )
}

function countOf(rooms: readonly RoomListItem[], status: RoomStatus): number {
  return rooms.filter((room) => room.status === status).length
}

function debtOf(room: RoomListItem): number {
  return room.lease?.debtAmount ?? 0
}

function matchesFilter(room: RoomListItem, filter: RoomFilter): boolean {
  if (filter === 'IN_DEBT') {
    return debtOf(room) > 0
  }
  return filter === null || room.status === filter
}

function statusSummaryOf(rooms: readonly RoomListItem[]): string {
  return summaryStatuses
    .map(
      (status) =>
        ` · ${String(countOf(rooms, status))} ${roomStatusLabels[status].toLocaleLowerCase('vi')}`,
    )
    .join('')
}

function RoomList({ rooms, search }: { rooms: readonly RoomListItem[]; search: string }) {
  const [chosenFilter, setChosenFilter] = useState<RoomFilter>(null)
  const shownRooms = rooms.filter(
    (room) =>
      matchesFilter(room, chosenFilter) &&
      matchesSearch(search, room.code, room.lease?.mainTenantName ?? null),
  )
  const filters: readonly { value: RoomFilter; label: string; count: number }[] = [
    { value: null, label: 'Tất cả', count: rooms.length },
    { value: 'IN_DEBT', label: 'Còn nợ', count: rooms.filter((room) => debtOf(room) > 0).length },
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
            aria-pressed={filter.value === chosenFilter}
            onClick={() => {
              setChosenFilter(filter.value)
            }}
          >
            {filter.label} {filter.count}
          </button>
        ))}
      </div>
      {shownRooms.length === 0 ? (
        <p>Không có phòng nào như đang lọc.</p>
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
                  {room.lease ? (
                    <>
                      <span>{room.lease.mainTenantName}</span>
                      <span className="note">{leaseNoteOf(room.lease)}</span>
                    </>
                  ) : (
                    <>
                      <span className="rental-muted narrow-only" aria-hidden="true">
                        —
                      </span>
                      <span className="rental-muted wide-only" aria-hidden="true">
                        {roomStatusLabels[room.status]}
                      </span>
                      <span className="note">
                        {formatMoney(room.rent)}/<wbr />
                        tháng
                      </span>
                    </>
                  )}
                </span>
                {debtOf(room) > 0 ? (
                  <StatusTag tone="bad">Nợ {formatMoney(debtOf(room))}</StatusTag>
                ) : (
                  <StatusTag tone={statusTones[room.status]}>
                    {roomStatusLabels[room.status]}
                  </StatusTag>
                )}
              </Link>
            </li>
          ))}
        </ul>
      )}
    </>
  )
}

/** Điều đáng chú ý nhất của hợp đồng: sắp hết hạn, mới vào tháng này, còn lại là số người và xe. */
function leaseNoteOf(lease: RoomLeaseSummary): string {
  const today = vietnamDateOf(new Date())
  if (lease.endDate !== null && isExpiringSoon(lease.endDate, today)) {
    return `Hết hạn ${formatDate(lease.endDate)}`
  }
  return lease.startDate.slice(0, 7) === today.slice(0, 7)
    ? `Vào ${formatDayMonth(lease.startDate)}`
    : occupancyOf(lease)
}
