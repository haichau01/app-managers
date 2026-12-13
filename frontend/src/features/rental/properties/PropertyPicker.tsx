import { useMatch, useNavigate } from 'react-router'
import { rentalPath, rentalPaths } from '../rentalPaths'
import { useRentalAccess } from '../useRental'
import { useOpenPropertyId } from './usePropertyScope'

/**
 * Ô đổi khu cho người có nhiều khu (cấp cao nhất); người một khu thì không hiện. Máy tính nằm trên menu ngang, điện
 * thoại nằm ở đầu trang, nên mỗi nơi một `id`.
 */
export function PropertyPicker({ id }: { id: string }) {
  const navigate = useNavigate()
  const { data: access } = useRentalAccess()
  const openPropertyId = useOpenPropertyId()
  // Đổi khu thì ở lại đúng mục đang xem; trang của một phòng, một phiếu thì về danh sách
  const section = useMatch(`${rentalPath}/properties/:propertyId/:section/*`)?.params.section
  const properties = access?.properties ?? []
  if (properties.length < 2 || !properties.some((property) => property.id === openPropertyId)) {
    return null
  }

  return (
    <div className="property-picker">
      <label className="visually-hidden" htmlFor={id}>
        Nhà trọ đang xem
      </label>
      <select
        id={id}
        className="text-input"
        value={String(openPropertyId)}
        onChange={(event) => {
          void navigate(sectionPathOf(section, Number(event.target.value)))
        }}
      >
        {properties.map((property) => (
          <option key={property.id} value={String(property.id)}>
            {property.name}
          </option>
        ))}
      </select>
    </div>
  )
}

function sectionPathOf(section: string | undefined, propertyId: number): string {
  switch (section) {
    case 'overview':
      return rentalPaths.overview(propertyId)
    case 'report':
      return rentalPaths.report(propertyId)
    case 'settings':
      return rentalPaths.propertySettings(propertyId)
    case 'bills':
      return rentalPaths.bills(propertyId)
    case 'meter-readings':
      return rentalPaths.meterSheet(propertyId)
    case 'cashbook':
      return rentalPaths.cashbook(propertyId)
    default:
      return rentalPaths.rooms(propertyId)
  }
}
