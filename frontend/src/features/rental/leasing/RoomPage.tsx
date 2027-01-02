import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { DeleteWithConfirm } from '../../../shared/DeleteWithConfirm'
import { formatDate } from '../../../shared/format/dateTime'
import { formatDecimal, formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useIsDesktop } from '../../../shared/useIsDesktop'
import {
  useNoticeFromPreviousPage,
  type NoticeState,
} from '../../../shared/useNoticeFromPreviousPage'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import { BillDebtTag } from '../billing/BillDebtTag'
import { formatPeriod } from '../billing/billingPeriod'
import { CollectRentSheet } from '../billing/CollectRentSheet'
import { formatWaterReading } from '../billing/readingText'
import { rentalApi, type Lease, type LeaseBill, type RoomDetail } from '../rentalApi'
import { ElectricityIcon, WaterIcon } from '../rentalIcons'
import { roomName, roomStatusLabels } from '../rentalLabels'
import { rentalPaths } from '../rentalPaths'
import { StatusTag } from '../StatusTag'
import { useRefreshRental, useRentalAccess, useRoom } from '../useRental'
import { DepositSheet } from './DepositSheet'
import { formatDayMonth } from './leaseDates'
import './leasing.css'
import { PastLeases } from './PastLeases'
import { maskPhone, occupancyOf } from './tenantLabels'

/** PM03: hợp đồng, khách, chỉ số gần nhất, hoá đơn, nợ và lịch sử thuê của một phòng. */
export function RoomPage() {
  const { property } = usePropertyScope()
  const { roomId = '' } = useParams()
  const query = useRoom(property.id, roomId)

  return (
    <div className="rental-page">
      {query.data === undefined && (
        <PropertyPageHeader back={{ to: rentalPaths.rooms(property.id), label: 'Phòng' }} />
      )}
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(room) => <RoomView room={room} />}
      </ScreenStateView>
    </div>
  )
}

function RoomView({ room }: { room: RoomDetail }) {
  const { property, canWrite } = usePropertyScope()
  const isDesktop = useIsDesktop()
  const [notice, setNotice] = useNoticeFromPreviousPage()
  const lease = room.currentLease
  const actions = canWrite && (
    <>
      {lease && (
        <Link className="button" to="move-out">
          Trả phòng
        </Link>
      )}
      <MainAction room={room} onSaved={setNotice} />
    </>
  )

  return (
    <>
      <PropertyPageHeader
        title={roomName(room.code)}
        back={{ to: rentalPaths.rooms(property.id), label: 'Phòng' }}
        note={[property.name, room.floorOrWing, roomStatusLabels[room.status]]
          .filter((part) => part !== null)
          .join(' · ')}
        actions={
          <>
            <Link className="button button-plain" to="edit">
              <span>
                Sửa<span className="wide-only"> phòng</span>
              </span>
            </Link>
            {isDesktop && actions}
          </>
        }
      />
      <p className="form-success" role="status">
        {notice}
      </p>
      {lease ? (
        <LeaseSections lease={lease} onSaved={setNotice} />
      ) : (
        <EmptyRoomSection room={room} />
      )}
      <PastLeases room={room} />
      {canWrite && <RoomManagement room={room} />}
      {!isDesktop && actions && <div className="sticky-action room-actions">{actions}</div>}
    </>
  )
}

/** Việc chính của phòng lúc này: cho thuê, thu nợ, hoặc nhận nốt tiền cọc còn thiếu. */
function MainAction({ room, onSaved }: { room: RoomDetail; onSaved: (notice: string) => void }) {
  const lease = room.currentLease
  if (room.status === 'VACANT') {
    return (
      <Link className="button-primary room-action" to="lease/new">
        Cho thuê
      </Link>
    )
  }
  if (lease === null) {
    return null
  }
  return lease.debtAmount > 0 ? (
    <CollectRentAction roomCode={room.code} lease={lease} onSaved={onSaved} />
  ) : (
    <ReceiveDepositAction lease={lease} className="button-primary room-action" onSaved={onSaved} />
  )
}

function CollectRentAction({
  roomCode,
  lease,
  onSaved,
}: {
  roomCode: string
  lease: Lease
  onSaved: (notice: string) => void
}) {
  const [isCollecting, setIsCollecting] = useState(false)
  return (
    <>
      <button
        type="button"
        className="button-primary room-action"
        onClick={() => {
          setIsCollecting(true)
        }}
      >
        Thu {formatMoney(lease.debtAmount)}
      </button>
      {isCollecting && (
        <CollectRentSheet
          leaseId={lease.id}
          roomCode={roomCode}
          debt={lease.debtAmount}
          onClose={() => {
            setIsCollecting(false)
          }}
          onSaved={onSaved}
        />
      )}
    </>
  )
}

/** Không hiện gì khi đã giữ đủ cọc. */
function ReceiveDepositAction({
  lease,
  className,
  onSaved,
}: {
  lease: Lease
  className: string
  onSaved: (notice: string) => void
}) {
  const [isReceivingDeposit, setIsReceivingDeposit] = useState(false)
  if (lease.depositHeld >= lease.depositAmount) {
    return null
  }
  return (
    <>
      <button
        type="button"
        className={className}
        onClick={() => {
          setIsReceivingDeposit(true)
        }}
      >
        Nhận cọc {formatMoney(lease.depositAmount - lease.depositHeld)}
      </button>
      {isReceivingDeposit && (
        <DepositSheet
          lease={lease}
          onClose={() => {
            setIsReceivingDeposit(false)
          }}
          onSaved={onSaved}
        />
      )}
    </>
  )
}

/** Nhân đôi, xoá phòng: ít dùng nên ở cuối trang, xa nút chính. */
function RoomManagement({ room }: { room: RoomDetail }) {
  const { property } = usePropertyScope()
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const { data: access } = useRentalAccess()
  // PF24: đã từng cho thuê thì chỉ cấp cao nhất và quản trị xoá mềm được, và phải trả phòng trước
  const canDelete = !room.hasLeases || (access?.isSuperAdmin === true && room.currentLease === null)

  return (
    <div className="room-management">
      <Link className="button full-width" to={rentalPaths.duplicateRoom(property.id, room.id)}>
        Nhân đôi phòng
      </Link>
      {canDelete && (
        <DeleteWithConfirm
          buttonLabel="Xoá phòng"
          question={
            <>
              Xoá <strong>{roomName(room.code)}</strong>? Không lấy lại được.
              {room.hasLeases && ' Phòng đã từng cho thuê: hoá đơn và báo cáo cũ vẫn giữ nguyên.'}
            </>
          }
          remove={() =>
            room.hasLeases
              ? rentalApi.softDeleteRoom(property.id, room.id)
              : rentalApi.deleteRoom(property.id, room.id)
          }
          errorMessageOf={errorMessageOf}
          onAsk={() => undefined}
          onDeleted={async () => {
            // Chuyển trang trước: làm mới trước thì trang này hỏi lại phòng vừa xoá
            await navigate(rentalPaths.rooms(property.id), {
              state: { notice: `Đã xoá ${roomName(room.code)}.` } satisfies NoticeState,
            })
            await refresh()
          }}
        />
      )}
    </div>
  )
}

function EmptyRoomSection({ room }: { room: RoomDetail }) {
  return (
    <section className="rental-panel room-empty">
      <p>
        {room.status === 'VACANT'
          ? 'Phòng đang trống.'
          : 'Phòng đang sửa. Bấm Sửa, đổi trạng thái sang Trống để cho thuê.'}
      </p>
      <dl className="rental-lines">
        <Line label="Giá thuê" value={`${formatMoney(room.rent)}/tháng`} />
        <Line label="Số người tối đa" value={String(room.maxOccupants)} />
      </dl>
    </section>
  )
}

function LeaseSections({ lease, onSaved }: { lease: Lease; onSaved: (notice: string) => void }) {
  const { canWrite } = usePropertyScope()
  const missingDeposit = lease.depositAmount - lease.depositHeld
  const reading = lease.latestReading

  return (
    <div className="room-sections">
      <section className="room-section">
        <h2 className="wide-only">Khách thuê</h2>
        <div className="room-section-card room-tenant">
          <p className="room-tenant-name">
            {lease.mainTenant.fullName}{' '}
            {lease.debtAmount > 0 && (
              <StatusTag tone="bad">Nợ {formatMoney(lease.debtAmount)}</StatusTag>
            )}
          </p>
          <p className="note">
            {lease.mainTenant.phone !== null && `${maskPhone(lease.mainTenant.phone)} · `}
            {occupancyOf(lease)}
          </p>
          <Link className="room-link" to={`tenants/${String(lease.mainTenant.id)}`}>
            Xem khách thuê và CCCD
          </Link>
        </div>
      </section>
      <section className="room-section">
        <h2>Hợp đồng</h2>
        <div className="room-section-card">
          <dl className="rental-lines">
            <Line label="Từ ngày" value={formatDate(lease.startDate)} />
            <Line label="Giá thuê" value={formatMoney(lease.rent)} />
            <Line label="Tiền cọc đang giữ" value={formatMoney(lease.depositHeld)} />
            {missingDeposit > 0 && (
              <Line label="Tiền cọc còn thiếu" value={formatMoney(missingDeposit)} />
            )}
            {lease.serviceFees.length > 0 && (
              <Line
                label="Phí dịch vụ"
                value={lease.serviceFees.map((fee) => fee.name).join(', ')}
              />
            )}
          </dl>
          {/* Đang nợ thì nút chính là thu tiền, nhận cọc nằm ở đây */}
          {canWrite && lease.debtAmount > 0 && (
            <ReceiveDepositAction lease={lease} className="button room-deposit" onSaved={onSaved} />
          )}
          {canWrite && (
            <Link className="room-link" to="lease/edit">
              Sửa hợp đồng
            </Link>
          )}
        </div>
      </section>
      <section className="room-section room-section-reading">
        <h2>Chỉ số gần nhất · {formatDayMonth(reading.readOn)}</h2>
        <div className="room-section-card room-readings">
          <div>
            <p className="note room-reading-label">
              <ElectricityIcon />
              Điện
            </p>
            <p className="room-reading">
              {formatDecimal(reading.electricityReading)} <span className="note">kWh</span>
            </p>
            {reading.electricityUsage !== null && (
              <p className="note">+{formatDecimal(reading.electricityUsage)} kWh</p>
            )}
          </div>
          {reading.waterReading !== null && (
            <div>
              <p className="note room-reading-label">
                <WaterIcon />
                Nước
              </p>
              <p className="room-reading">
                {formatWaterReading(reading.waterReading)} <span className="note">m³</span>
              </p>
              {reading.waterUsage !== null && (
                <p className="note">+{formatWaterReading(reading.waterUsage)} m³</p>
              )}
            </div>
          )}
        </div>
      </section>
      {lease.bills.length > 0 && <LeaseBills bills={lease.bills} />}
    </div>
  )
}

function LeaseBills({ bills }: { bills: readonly LeaseBill[] }) {
  const { property } = usePropertyScope()
  const isDesktop = useIsDesktop()

  return (
    <section className="room-section room-section-bills">
      <h2>Hoá đơn</h2>
      {isDesktop ? (
        <table className="rental-table">
          <thead>
            <tr>
              <th scope="col">Tháng</th>
              <th scope="col">Mã</th>
              <th scope="col" className="rental-number-cell">
                Tổng
              </th>
              <th scope="col" className="rental-number-cell">
                Còn nợ
              </th>
              <th scope="col">Trạng thái</th>
            </tr>
          </thead>
          <tbody>
            {bills.map((bill) => (
              <tr key={bill.id}>
                <td>
                  <Link className="rental-table-link" to={rentalPaths.bill(property.id, bill.id)}>
                    {formatPeriod(bill.period)}
                  </Link>
                </td>
                <td className="rental-muted">{bill.code}</td>
                <td className="rental-number-cell">{formatMoney(bill.totalAmount)}</td>
                <td className="rental-number-cell">{formatMoney(bill.debtAmount)}</td>
                <td>
                  <BillDebtTag debtAmount={bill.debtAmount} />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      ) : (
        <ul className="rental-rows">
          {bills.map((bill) => (
            <li key={bill.id}>
              <Link className="rental-row bill-row" to={rentalPaths.bill(property.id, bill.id)}>
                <span className="rental-row-text">
                  <span>Tháng {formatPeriod(bill.period)}</span>
                  <span className="note">{formatMoney(bill.totalAmount)}</span>
                </span>
                <BillDebtTag debtAmount={bill.debtAmount} />
              </Link>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

function Line({ label, value }: { label: string; value: string }) {
  return (
    <div>
      <dt>{label}</dt>
      <dd>{value}</dd>
    </div>
  )
}
