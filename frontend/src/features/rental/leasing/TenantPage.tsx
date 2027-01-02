import { DeleteRentalItem } from '../DeleteRentalItem'
import { useMutation, useQuery } from '@tanstack/react-query'
import { useRef, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { ConfirmPanel } from '../../../shared/ConfirmPanel'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { combineScreenStates } from '../../../shared/screen-state/combineScreenStates'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { PropertyPageHeader } from '../properties/PropertyPageHeader'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type Lease, type RoomDetail, type TenantDetail } from '../rentalApi'
import { bareRoomCode, roomName } from '../rentalLabels'
import { rentalPaths } from '../rentalPaths'
import { rentalQueryKeys, useRefreshRental, useRoom } from '../useRental'
import { TenantForm } from './TenantForm'
import { hasFullIdentity } from './tenantLabels'

/** PM06: xem, sửa khách chính hoặc người ở cùng của một phòng (PF08). */
export function TenantPage() {
  const { property } = usePropertyScope()
  const { roomId = '', tenantId = '' } = useParams()
  const roomQuery = useRoom(property.id, roomId)
  const tenantQuery = useQuery({
    queryKey: rentalQueryKeys.tenant(property.id, tenantId),
    queryFn: ({ signal }) => rentalApi.getTenant(property.id, tenantId, signal),
    // Rời màn là bỏ số CCCD khỏi bộ nhớ (mục 17.8)
    gcTime: 0,
  })
  const state = combineScreenStates(
    queryScreenState(roomQuery),
    queryScreenState(tenantQuery),
    (room, tenant) => ({ room, tenant }),
  )

  return (
    <>
      {state.kind !== 'ready' && (
        <PropertyPageHeader title="Khách thuê" back={{ to: '../..', label: 'Phòng' }} />
      )}
      <ScreenStateView
        state={state}
        emptyMessage=""
        onRetry={() => {
          void roomQuery.refetch()
          void tenantQuery.refetch()
        }}
      >
        {/* Từ khách chính sang người ở cùng là cùng trang: khoá theo khách để form không giữ số của người trước */}
        {({ room, tenant }) => <TenantEditForm key={tenant.id} room={room} tenant={tenant} />}
      </ScreenStateView>
    </>
  )
}

interface RoomTenant {
  room: RoomDetail
  tenant: TenantDetail
}

function TenantEditForm({ room, tenant }: RoomTenant) {
  const { property } = usePropertyScope()
  const navigate = useNavigate()
  const lease = room.currentLease
  const roomPath = rentalPaths.room(property.id, room.id)
  const isCoOccupant = lease?.coOccupants.some((occupant) => occupant.id === tenant.id) === true

  return (
    <TenantForm
      title="Khách thuê"
      heading={isCoOccupant ? 'Người ở cùng' : 'Khách chính'}
      note={`${roomName(room.code)} · ${property.name}`}
      back={{ to: roomPath, label: roomName(room.code) }}
      tenant={tenant}
      coOccupantOfLeaseId={null}
      onSaved={async () => {
        await navigate(roomPath, {
          state: { notice: 'Đã lưu khách thuê.' } satisfies NoticeState,
        })
      }}
    >
      {lease?.mainTenant.id === tenant.id && <CoOccupants room={room} lease={lease} />}
      {lease !== null && isCoOccupant && (
        <RemoveOccupant room={room} tenant={tenant} lease={lease} />
      )}
      <DeleteRentalItem
        kind="TENANT"
        entityId={tenant.id}
        label="Xoá khách thuê"
        name={tenant.fullName}
        nextPath={roomPath}
      />
    </TenantForm>
  )
}

function CoOccupants({ room, lease }: { room: RoomDetail; lease: Lease }) {
  const { property, canWrite } = usePropertyScope()
  const isFull = lease.coOccupants.length + 1 >= lease.occupantCount

  return (
    <div className="field">
      <h3 className="field-label co-occupants-title">Người ở cùng</h3>
      {lease.coOccupants.length > 0 && (
        <ul className="co-occupants">
          {lease.coOccupants.map((occupant) => (
            <li key={occupant.id}>
              <Link
                className="text-input co-occupant"
                to={rentalPaths.tenant(property.id, room.id, occupant.id)}
              >
                <span>{occupant.fullName}</span>
                <span className="note">{hasFullIdentity(occupant) ? 'Có CCCD' : 'Thiếu CCCD'}</span>
              </Link>
            </li>
          ))}
        </ul>
      )}
      {isFull && (
        <p className="note">
          Đã ghi đủ {lease.occupantCount} người của hợp đồng. Muốn thêm thì sửa số người ở hợp đồng
          trước.
        </p>
      )}
      {!isFull && canWrite && (
        <Link className="room-link" to="../new" relative="path">
          + Thêm người ở cùng
        </Link>
      )}
    </div>
  )
}

/** Người này không ở phòng nữa; hồ sơ vẫn giữ để tra cứu (mục 17.8). */
function RemoveOccupant({ room, tenant, lease }: RoomTenant & { lease: Lease }) {
  const { property, canWrite } = usePropertyScope()
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const isOnline = useOnlineStatus()
  const [isConfirming, setIsConfirming] = useState(false)
  const returnFocus = useRef(false)
  const remove = useMutation({
    mutationFn: () => rentalApi.removeOccupant(property.id, lease.id, tenant.id),
    onSuccess: async () => {
      await refresh()
      await navigate(rentalPaths.room(property.id, room.id), {
        state: {
          notice: `${tenant.fullName} không còn ở phòng ${bareRoomCode(room.code)}.`,
        } satisfies NoticeState,
      })
    },
  })

  if (!canWrite) {
    return null
  }
  if (!isConfirming) {
    return (
      <button
        ref={(button) => {
          // Không bỏ nữa thì khung hỏi biến mất: focus về nút này, không rơi về đầu trang
          if (returnFocus.current) {
            returnFocus.current = false
            button?.focus()
          }
        }}
        type="button"
        className="button button-danger"
        onClick={() => {
          setIsConfirming(true)
        }}
      >
        Không ở phòng này nữa
      </button>
    )
  }
  return (
    <ConfirmPanel
      label="Xác nhận bỏ người ở cùng"
      question={`Bỏ ${tenant.fullName} khỏi phòng ${bareRoomCode(room.code)}? Hồ sơ và ảnh CCCD vẫn giữ để tra cứu.`}
    >
      <div className="confirm-actions">
        <button
          type="button"
          className="button"
          disabled={remove.isPending}
          onClick={() => {
            returnFocus.current = true
            setIsConfirming(false)
          }}
        >
          Không bỏ
        </button>
        <button
          type="button"
          className="button button-danger"
          disabled={remove.isPending || !isOnline}
          onClick={() => {
            remove.mutate()
          }}
        >
          {remove.isPending ? 'Đang lưu...' : 'Bỏ khỏi phòng'}
        </button>
      </div>
      <p className="form-error" role="alert">
        {remove.error && errorMessageOf(remove.error)}
      </p>
    </ConfirmPanel>
  )
}
