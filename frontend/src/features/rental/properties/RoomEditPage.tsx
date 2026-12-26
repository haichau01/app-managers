import { useParams } from 'react-router'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { rentalApi } from '../rentalApi'
import { roomName } from '../rentalLabels'
import { rentalPaths } from '../rentalPaths'
import { useRoom } from '../useRental'
import { PropertyPageHeader } from './PropertyPageHeader'
import { usePropertyScope } from './usePropertyScope'
import { RoomForm } from './RoomForm'

/** PM05: xem và sửa một phòng (PF01). */
export function RoomEditPage() {
  const { property } = usePropertyScope()
  const { roomId = '' } = useParams()
  const query = useRoom(property.id, roomId)

  return (
    <>
      <PropertyPageHeader
        title="Sửa phòng"
        back={{ to: '..', label: query.data ? roomName(query.data.code) : 'Phòng' }}
      />
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(room) => (
          <RoomForm
            room={room}
            savedNotice="Đã lưu phòng."
            returnTo={rentalPaths.room(property.id, room.id)}
            save={(changes) => rentalApi.updateRoom(property.id, room.id, changes)}
          />
        )}
      </ScreenStateView>
    </>
  )
}
