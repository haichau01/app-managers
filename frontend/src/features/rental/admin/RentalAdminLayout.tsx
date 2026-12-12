import { Outlet } from 'react-router'
import { PageHeading } from '../../../shared/PageHeading'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ForbiddenView, ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { rentalPaths } from '../rentalPaths'
import { RentalTabs } from '../RentalTabs'
import { useRentalAccess } from '../useRental'

/** Mọi trang quản trị phòng trọ (PM14): chỉ cấp cao nhất. Máy chủ vẫn kiểm tra từng API. */
export function RentalAdminScope() {
  const query = useRentalAccess()

  return (
    <ScreenStateView
      state={queryScreenState(query)}
      emptyMessage=""
      onRetry={() => {
        void query.refetch()
      }}
    >
      {(access) =>
        access.isSuperAdmin ? (
          <Outlet />
        ) : (
          <>
            <PageHeading title="Không có quyền" />
            <ForbiddenView />
          </>
        )
      }
    </ScreenStateView>
  )
}

/** Ba mục của PM14: khu trọ, quản lý khu, nhật ký phòng trọ. */
export function RentalAdminLayout() {
  return (
    <>
      <PageHeading title="Quản trị phòng trọ" />
      <RentalTabs
        label="Mục quản trị phòng trọ"
        tabs={[
          { path: rentalPaths.admin, label: 'Khu trọ' },
          { path: rentalPaths.managers, label: 'Quản lý khu' },
          { path: rentalPaths.adminLogs, label: 'Nhật ký' },
        ]}
      />
      <Outlet />
    </>
  )
}
