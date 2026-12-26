import { useQuery } from '@tanstack/react-query'
import { useRef, useState } from 'react'
import { useSearchParams } from 'react-router'
import { ApiError } from '../../../shared/api/ApiError'
import { sendUntilKnown } from '../../../shared/api/sendUntilKnown'
import { combineScreenStates } from '../../../shared/screen-state/combineScreenStates'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { nextRoomCode } from '../leasing/nextRoomCode'
import { NewTenancyFields } from '../leasing/NewTenancyFields'
import { useNewTenancy } from '../leasing/useNewTenancy'
import { rentalApi, type RoomInput } from '../rentalApi'
import { rentalPaths, sourceRoomParam } from '../rentalPaths'
import { rentalQueryKeys, useFunds, useRoom } from '../useRental'
import { PropertyPageHeader } from './PropertyPageHeader'
import { RoomForm, type RoomDefaults } from './RoomForm'
import { usePropertyScope } from './usePropertyScope'

/** PM05: thêm phòng (PF01), hoặc nhân đôi một phòng đã có. */
export function RoomCreatePage() {
  const { property } = usePropertyScope()
  const [searchParams] = useSearchParams()
  const sourceRoomId = searchParams.get(sourceRoomParam)

  return (
    <>
      <PropertyPageHeader
        title={sourceRoomId === null ? 'Thêm phòng' : 'Nhân đôi phòng'}
        back={{ to: rentalPaths.rooms(property.id), label: 'Phòng' }}
      />
      {sourceRoomId === null ? <NewRoomForm /> : <DuplicateRoomForm sourceRoomId={sourceRoomId} />}
    </>
  )
}

function DuplicateRoomForm({ sourceRoomId }: { sourceRoomId: string }) {
  const { property } = usePropertyScope()
  const query = useRoom(property.id, sourceRoomId)
  return (
    <ScreenStateView
      state={queryScreenState(query)}
      emptyMessage=""
      onRetry={() => {
        void query.refetch()
      }}
    >
      {(room) => <NewRoomForm defaults={{ ...room, code: nextRoomCode(room.code) }} />}
    </ScreenStateView>
  )
}

function NewRoomForm({ defaults }: { defaults?: RoomDefaults }) {
  const { property } = usePropertyScope()
  const settingsQuery = useQuery({
    queryKey: rentalQueryKeys.property(property.id),
    queryFn: ({ signal }) => rentalApi.getProperty(property.id, signal),
  })
  const feesQuery = useQuery({
    queryKey: rentalQueryKeys.serviceFees(property.id),
    queryFn: ({ signal }) => rentalApi.listServiceFees(property.id, signal),
  })
  const fundsQuery = useFunds(property.id)
  const tenancy = useNewTenancy({
    settings: settingsQuery.data,
    fees: feesQuery.data,
    funds: fundsQuery.data,
  })
  // Phòng đã lưu mà phần khách lỗi: bấm lại thì sửa phòng đó, không thêm phòng thứ hai
  const savedRoomId = useRef<number | null>(null)
  const [isOnlyRoomSaved, setIsOnlyRoomSaved] = useState(false)

  async function save(room: RoomInput, isOccupied: boolean): Promise<void> {
    if (savedRoomId.current === null) {
      savedRoomId.current = await rentalApi.createRoom(property.id, room)
    } else {
      await rentalApi.updateRoom(property.id, savedRoomId.current, room)
    }
    if (!isOccupied) {
      return
    }
    const roomId = savedRoomId.current
    const lease = tenancy.toLease(room.rent)
    try {
      await sendUntilKnown(
        () => rentalApi.createLease(property.id, roomId, lease),
        () => undefined,
      )
    } catch (error) {
      setIsOnlyRoomSaved(true)
      if (error instanceof ApiError) {
        tenancy.showServerError(error)
      }
      throw error
    }
  }

  return (
    <>
      {isOnlyRoomSaved && (
        <p className="rental-warning" role="alert">
          Phòng đã thêm, nhưng chưa ghi được khách thuê. Sửa rồi bấm Lưu phòng lần nữa.
        </p>
      )}
      <RoomForm
        defaults={defaults}
        savedNotice="Đã thêm phòng."
        returnTo={rentalPaths.rooms(property.id)}
        isTenancyValid={tenancy.validate}
        renderTenancy={(rent) => (
          <ScreenStateView
            state={combineScreenStates(
              queryScreenState(settingsQuery),
              combineScreenStates(
                queryScreenState(feesQuery),
                queryScreenState(fundsQuery),
                (fees, funds) => ({ fees, funds }),
              ),
              (settings, rest) => ({ settings, ...rest }),
            )}
            emptyMessage=""
            onRetry={() => {
              void settingsQuery.refetch()
              void feesQuery.refetch()
              void fundsQuery.refetch()
            }}
          >
            {({ funds }) => <NewTenancyFields tenancy={tenancy} rent={rent} funds={funds} />}
          </ScreenStateView>
        )}
        save={save}
      />
    </>
  )
}
