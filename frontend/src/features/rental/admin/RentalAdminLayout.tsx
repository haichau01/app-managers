import { Outlet } from 'react-router'
import { PageHeading } from '../../../shared/PageHeading'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ForbiddenView, ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { LogsIcon, ManagersIcon, PropertyIcon, TrashIcon } from '../rentalIcons'
import { PageHeader } from '../../../shared/PageHeader'
import { rentalPaths } from '../rentalPaths'
import { RentalSections } from '../RentalSections'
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

/** Các mục của PM14: khu trọ, quản lý khu, nhật ký phòng trọ, Thùng rác. */
export function RentalAdminLayout() {
  return (
    <RentalSections
      label="Mục quản trị phòng trọ"
      header={<PageHeader title="Tất cả nhà trọ" back={{ to: rentalPaths.more, label: 'Thêm' }} />}
      sections={[
        { path: rentalPaths.admin, label: 'Nhà trọ', icon: <PropertyIcon /> },
        { path: rentalPaths.managers, label: 'Quản lý nhà trọ', icon: <ManagersIcon /> },
        { path: rentalPaths.adminLogs, label: 'Nhật ký', icon: <LogsIcon /> },
        { path: rentalPaths.trash, label: 'Thùng rác', icon: <TrashIcon /> },
      ]}
      note={
        <>
          Cài đặt rửa xe ở trang riêng: chuyển sang <strong>Rửa xe</strong> rồi mở Cài đặt.
        </>
      }
    >
      <Outlet />
    </RentalSections>
  )
}
