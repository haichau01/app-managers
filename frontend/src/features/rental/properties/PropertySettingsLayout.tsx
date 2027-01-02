import { Outlet } from 'react-router'
import { FundsIcon, LockIcon, LogsIcon, SettingsIcon, TrashIcon } from '../rentalIcons'
import { PageHeader } from '../../../shared/PageHeader'
import { useIsDesktop } from '../../../shared/useIsDesktop'
import { rentalPaths } from '../rentalPaths'
import { RentalSections } from '../RentalSections'
import { useRentalAccess } from '../useRental'
import { PropertyNotices } from './PropertyPageHeader'
import { usePropertyScope } from './usePropertyScope'

/** PM16 Quản trị khu: cài đặt khu kèm phí dịch vụ, quỹ và tài khoản; cấp cao nhất có thêm ảnh CCCD khách cũ và nhật ký khu. */
export function PropertySettingsLayout() {
  const scope = usePropertyScope()
  const { data: access } = useRentalAccess()
  const isDesktop = useIsDesktop()
  const { id, name } = scope.property

  return (
    <RentalSections
      label="Mục quản trị nhà trọ"
      header={
        <PageHeader
          // Máy tính: cột hẹp, và tên nhà trọ đã có trên menu
          title={isDesktop ? 'Cài đặt' : 'Cài đặt nhà trọ này'}
          back={{ to: rentalPaths.more, label: 'Thêm' }}
        />
      }
      sections={[
        {
          path: rentalPaths.propertySettings(id),
          label: 'Cài đặt',
          wideLabel: ' nhà trọ',
          icon: <SettingsIcon />,
        },
        {
          path: rentalPaths.funds(id),
          label: 'Quỹ',
          wideLabel: ' và tài khoản',
          icon: <FundsIcon />,
        },
        { path: rentalPaths.propertyTrash(id), label: 'Thùng rác', icon: <TrashIcon /> },
        ...(access?.isSuperAdmin === true
          ? [
              {
                path: rentalPaths.formerTenants(id),
                label: 'Khách cũ',
                wideLabel: '',
                icon: <LockIcon />,
              },
              // Nhật ký chỉ cấp cao nhất xem (bảng 17.2, sửa ở 1.46)
              {
                path: rentalPaths.propertyLogs(id),
                label: 'Nhật ký',
                wideLabel: ' nhà trọ',
                icon: <LogsIcon />,
              },
            ]
          : []),
      ]}
      note={
        access?.isSuperAdmin === false &&
        `Chỉ thấy ${name}. Tài khoản do quản trị cấp cao nhất tạo; quên mật khẩu thì nhờ quản trị đặt lại.`
      }
    >
      <PropertyNotices />
      <Outlet context={scope} />
    </RentalSections>
  )
}
