import { BreadcrumbHeading } from '../../../shared/BreadcrumbHeading'
import { rentalApi } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { usePropertyScope } from './usePropertyScope'
import { RoomForm } from './RoomForm'

/** PM05: thêm phòng (PF01). */
export function RoomCreatePage() {
  const { property } = usePropertyScope()

  return (
    <>
      <BreadcrumbHeading
        to={rentalPaths.rooms(property.id)}
        parentLabel="Phòng"
        title="Thêm phòng"
      />
      <RoomForm
        submitLabel="Thêm phòng"
        savedNotice="Đã thêm phòng."
        save={(room) => rentalApi.createRoom(property.id, room)}
      />
    </>
  )
}
