import { rentalApi } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { PropertyPageHeader } from './PropertyPageHeader'
import { usePropertyScope } from './usePropertyScope'
import { RoomForm } from './RoomForm'

/** PM05: thêm phòng (PF01). */
export function RoomCreatePage() {
  const { property } = usePropertyScope()

  return (
    <>
      <PropertyPageHeader
        title="Thêm phòng"
        back={{ to: rentalPaths.rooms(property.id), label: 'Phòng' }}
      />
      <RoomForm
        savedNotice="Đã thêm phòng."
        returnTo={rentalPaths.rooms(property.id)}
        save={(room) => rentalApi.createRoom(property.id, room)}
      />
    </>
  )
}
