import { useQuery } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { formatDate, formatTime, vietnamDateOf } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { daysInPeriod, formatPeriod } from '../billing/billingPeriod'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type PropertyOverview } from '../rentalApi'
import { bareRoomCode, roomName } from '../rentalLabels'
import { rentalPaths } from '../rentalPaths'
import { StatusTag, type TagTone } from '../StatusTag'
import { rentalQueryKeys, useRentalAccess } from '../useRental'
import { AllPropertiesSummary } from './AllPropertiesSummary'
import { Figure, Figures } from './Figures'
import './reports.css'
import { sharePercentOf } from './revenueItems'

/** PM01: số của tháng này và việc cần làm ở khu (PF18, PF19). */
export function OverviewPage() {
  const { property } = usePropertyScope()
  const { data: access } = useRentalAccess()
  const query = useQuery({
    queryKey: rentalQueryKeys.overview(property.id),
    queryFn: ({ signal }) => rentalApi.getOverview(property.id, signal),
  })

  return (
    <div className="rental-page">
      <PropertyPageHeader
        title="Tổng quan"
        summary={
          query.data &&
          `Tháng ${formatPeriod(query.data.period)} · cập nhật ${formatTime(new Date(query.dataUpdatedAt).toISOString())}`
        }
      />
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(overview) => (
          <>
            <OverviewFigures overview={overview} />
            <TodoList overview={overview} />
            {access?.isSuperAdmin && access.properties.length > 1 && (
              <AllPropertiesSummary period={overview.period} />
            )}
          </>
        )}
      </ScreenStateView>
    </div>
  )
}

function OverviewFigures({ overview }: { overview: PropertyOverview }) {
  const { report, occupiedRoomCount, rentableRoomCount, indebtedRooms } = overview
  const debtAmount = indebtedRooms.reduce((total, room) => total + room.debtAmount, 0)
  const occupancy = sharePercentOf(occupiedRoomCount, rentableRoomCount)

  return (
    <Figures label="Số của tháng này">
      <Figure
        label="Doanh thu"
        value={formatMoney(report.revenue.total)}
        note={`${String(report.billCount)} hoá đơn`}
      />
      <Figure
        label="Đã thu trong tháng"
        value={formatMoney(report.receivedAmount)}
        note="Cả tiền trả nợ cũ"
        tone="good"
      />
      <Figure
        label="Còn nợ"
        value={formatMoney(debtAmount)}
        note="Khách đang thuê, mọi tháng"
        tone={debtAmount > 0 ? 'bad' : undefined}
      />
      <Figure
        label="Lấp đầy"
        value={`${String(occupiedRoomCount)}/${String(rentableRoomCount)} phòng`}
        note={`${String(Math.round(occupancy))}%, không tính phòng đang sửa`}
      />
      <Figure label="Cọc đang giữ" value={formatMoney(report.depositHeld)} />
      <Figure label="Số dư quỹ" value={formatMoney(overview.fundBalance)} />
    </Figures>
  )
}

/** Việc cần làm của khu (mục 17.3 "Nhắc việc"). */
function TodoList({ overview }: { overview: PropertyOverview }) {
  const { property } = usePropertyScope()
  const { unreadRoomCount, indebtedRooms, expiringLeases, vacantRooms } = overview
  const hasNothingToDo =
    unreadRoomCount === 0 &&
    indebtedRooms.length === 0 &&
    expiringLeases.length === 0 &&
    vacantRooms.length === 0

  return (
    <section className="rental-section">
      <h2>Cần làm</h2>
      {hasNothingToDo ? (
        <p>Không có việc nào cần làm.</p>
      ) : (
        <ul className="rental-rows">
          {unreadRoomCount > 0 && (
            <TodoLink
              to={rentalPaths.meterSheet(property.id)}
              tone="warn"
              mark={String(unreadRoomCount)}
            >
              phòng chưa chốt chỉ số tháng {formatPeriod(overview.period)} (ngày làm hoá đơn:{' '}
              {billingDateOf(overview)})
            </TodoLink>
          )}
          {indebtedRooms.length > 0 && (
            <li>
              <details className="todo-debts">
                <summary className="rental-row">
                  <StatusTag tone="bad">{indebtedRooms.length}</StatusTag>{' '}
                  <span className="rental-row-text">phòng còn nợ</span>
                  <Chevron />
                </summary>
                <ul>
                  {indebtedRooms.map((room) => (
                    <li key={room.roomId}>
                      <Link className="rental-row" to={rentalPaths.room(property.id, room.roomId)}>
                        <span className="rental-row-text">{roomName(room.roomCode)}</span>{' '}
                        <span className="visually-hidden">còn nợ</span>{' '}
                        <span className="todo-debt">{formatMoney(room.debtAmount)}</span>
                      </Link>
                    </li>
                  ))}
                </ul>
              </details>
            </li>
          )}
          {expiringLeases.map((lease) => (
            <TodoLink
              key={lease.roomId}
              to={rentalPaths.room(property.id, lease.roomId)}
              tone="info"
              mark="!"
            >
              Hợp đồng phòng {bareRoomCode(lease.roomCode)}{' '}
              {lease.endDate < vietnamDateOf(new Date()) ? 'đã hết hạn từ' : 'hết hạn'}{' '}
              {formatDate(lease.endDate)}
            </TodoLink>
          ))}
          {vacantRooms.length > 0 && (
            <TodoLink
              to={rentalPaths.rooms(property.id)}
              tone="idle"
              mark={String(vacantRooms.length)}
            >
              phòng trống: {vacantRooms.map((room) => room.roomCode).join(', ')}
            </TodoLink>
          )}
        </ul>
      )}
    </section>
  )
}

interface TodoLinkProps {
  to: string
  tone: TagTone
  /** Số việc, hoặc "!" khi dòng chỉ nói một việc. */
  mark: string
  children: ReactNode
}

function TodoLink({ to, tone, mark, children }: TodoLinkProps) {
  return (
    <li>
      <Link className="rental-row" to={to}>
        <StatusTag tone={tone}>{mark}</StatusTag> <span className="todo-text">{children}</span>
        <Chevron />
      </Link>
    </li>
  )
}

function Chevron() {
  return (
    <span className="rental-chevron" aria-hidden="true">
      ›
    </span>
  )
}

/** Ngày làm hoá đơn của tháng này; không đặt thì là ngày cuối tháng (PF01). */
function billingDateOf({ period, billingDay }: PropertyOverview): string {
  const lastDay = daysInPeriod(period)
  const day = Math.min(billingDay ?? lastDay, lastDay)
  return `${String(day).padStart(2, '0')}/${period.slice(5)}`
}
