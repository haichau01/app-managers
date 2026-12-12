import { Navigate } from 'react-router'
import { PageHeading } from '../../shared/PageHeading'
import { queryScreenState } from '../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../shared/screen-state/ScreenStateView'
import { rentalPaths } from './rentalPaths'
import { useRentalAccess } from './useRental'

/** Mở phòng trọ thì vào thẳng khu đầu tiên của mình. Cấp cao nhất chưa có khu nào thì sang trang quản trị để thêm. */
export function RentalStartPage() {
  const query = useRentalAccess()

  return (
    <ScreenStateView
      state={queryScreenState(query)}
      emptyMessage=""
      onRetry={() => {
        void query.refetch()
      }}
    >
      {(access) => {
        const firstProperty = access.properties[0]
        if (firstProperty) {
          return <Navigate to={rentalPaths.overview(firstProperty.id)} replace />
        }
        if (access.isSuperAdmin) {
          return <Navigate to={rentalPaths.admin} replace />
        }
        return (
          <>
            <PageHeading title="Phòng trọ" />
            <p>Bạn chưa được giao nhà trọ nào. Liên hệ quản trị.</p>
          </>
        )
      }}
    </ScreenStateView>
  )
}
