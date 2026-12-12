import { useQuery } from '@tanstack/react-query'
import { useParams } from 'react-router'
import { BreadcrumbHeading } from '../../../shared/BreadcrumbHeading'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { rentalApi } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { rentalQueryKeys } from '../useRental'
import { usePropertyScope } from './usePropertyScope'
import { RoomForm } from './RoomForm'

/** PM05: xem và sửa một phòng (PF01). */
export function RoomEditPage() {
  const { property } = usePropertyScope()
  const { roomId = '' } = useParams()
  const query = useQuery({
    queryKey: rentalQueryKeys.room(property.id, roomId),
    queryFn: ({ signal }) => rentalApi.getRoom(property.id, roomId, signal),
  })

  return (
    <>
      <BreadcrumbHeading
        to={rentalPaths.rooms(property.id)}
        parentLabel="Phòng"
        title={query.data && `Phòng ${query.data.code}`}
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
            submitLabel="Lưu"
            savedNotice={`Đã lưu phòng ${room.code}.`}
            save={(changes) => rentalApi.updateRoom(property.id, room.id, changes)}
          />
        )}
      </ScreenStateView>
    </>
  )
}
