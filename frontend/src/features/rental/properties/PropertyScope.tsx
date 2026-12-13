import { Link, Outlet, useParams } from 'react-router'
import { PageHeading } from '../../../shared/PageHeading'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { rentalPath } from '../rentalPaths'
import { useRentalAccess } from '../useRental'
import type { PropertyScopeValue } from './usePropertyScope'

/** Bao mọi trang của một khu: khu không được giao thì báo không tìm thấy (17.2). */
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
        if (!property) {
          return (
            <>
              <PageHeading title="Không tìm thấy nhà trọ này" />
              <Link className="button" to={rentalPath}>
                Về nhà trọ của tôi
              </Link>
            </>
          )
        }
        const scope: PropertyScopeValue = {
          property,
          canWrite: access.isSuperAdmin || property.underMaintenanceSince === null,
        }
        // Đổi khu thì dựng lại trang: form đang mở không giữ số của khu cũ
        return <Outlet key={property.id} context={scope} />
      }}
    </ScreenStateView>
  )
}
