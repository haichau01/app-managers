import { Outlet, useMatch, useNavigate, useParams } from 'react-router'
import { PageHeading } from '../../../shared/PageHeading'
import { formatDateTime } from '../../../shared/format/dateTime'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import type { PropertyChoice, RentalAccess } from '../rentalApi'
import { rentalPath, rentalPaths } from '../rentalPaths'
import { useRentalAccess } from '../useRental'
import type { PropertyScopeValue } from './usePropertyScope'

/** Bao mọi trang của một khu: khu không được giao thì báo không tìm thấy, khu đang bảo trì thì báo chỉ xem (17.2). */
export function PropertyScope() {
  const query = useRentalAccess()
  const { propertyId } = useParams()

  return (
    <ScreenStateView
      state={queryScreenState(query)}
      emptyMessage=""
      onRetry={() => {
        void query.refetch()
      }}
    >
      {(access) => {
        const property = access.properties.find((choice) => String(choice.id) === propertyId)
        return property ? (
          <OpenProperty access={access} property={property} />
        ) : (
          <PageHeading title="Không tìm thấy khu này" />
        )
      }}
    </ScreenStateView>
  )
}

function OpenProperty({ access, property }: { access: RentalAccess; property: PropertyChoice }) {
  const scope: PropertyScopeValue = {
    property,
    canWrite: access.isSuperAdmin || property.underMaintenanceSince === null,
  }

  return (
    <>
      <div className="property-bar">
        {access.properties.length > 1 ? (
          <PropertyPicker properties={access.properties} current={property} />
        ) : (
          <p className="property-name">{property.name}</p>
        )}
        {property.underMaintenanceSince !== null && (
          <p className="maintenance-note">
            Khu đang bảo trì từ {formatDateTime(property.underMaintenanceSince)}
            {!scope.canWrite && '. Chỉ xem được, liên hệ quản trị.'}
          </p>
        )}
      </div>
      {/* Đổi khu thì dựng lại trang: form đang mở không giữ số của khu cũ */}
      <Outlet key={property.id} context={scope} />
    </>
  )
}

function PropertyPicker({
  properties,
  current,
}: {
  properties: readonly PropertyChoice[]
  current: PropertyChoice
}) {
  const navigate = useNavigate()
  // Đổi khu thì ở lại đúng mục đang xem; trang của một phòng, một phiếu thì về danh sách
  const section = useMatch(`${rentalPath}/properties/:propertyId/:section/*`)?.params.section

  return (
    <div className="field">
      <label className="visually-hidden" htmlFor="current-property">
        Khu đang xem
      </label>
      <select
        id="current-property"
        className="text-input"
        value={String(current.id)}
        onChange={(event) => {
          const nextId = Number(event.target.value)
          void navigate(sectionPathOf(section, nextId))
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
    case 'settings':
      return rentalPaths.propertySettings(propertyId)
    case 'cashbook':
      return rentalPaths.cashbook(propertyId)
    default:
      return rentalPaths.rooms(propertyId)
  }
}
