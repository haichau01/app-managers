import { Outlet } from 'react-router'
import { FundsIcon, LockIcon, LogsIcon, SettingsIcon } from '../rentalIcons'
import { RentalPageHeader } from '../RentalPageHeader'
import { rentalPaths } from '../rentalPaths'
import { RentalSections } from '../RentalSections'
import { useRentalAccess } from '../useRental'
import { PropertyNotices } from './PropertyPageHeader'
import { usePropertyScope } from './usePropertyScope'

/** PM16 Quản trị khu: cài đặt khu kèm phí dịch vụ, quỹ và tài khoản, nhật ký của khu. */
export function PropertySettingsLayout() {
  const scope = usePropertyScope()
  const { data: access } = useRentalAccess()
  const { id, name } = scope.property

  return (
    <RentalSections
      label="Mục quản trị nhà trọ"
      header={
        <RentalPageHeader
          title={`Quản trị ${name}`}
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
        ...(access?.isSuperAdmin === true
          ? [
              {
                path: rentalPaths.formerTenants(id),
                label: 'Khách cũ',
                wideLabel: ', ảnh CCCD',
                icon: <LockIcon />,
              },
            ]
          : []),
        {
          path: rentalPaths.propertyLogs(id),
          label: 'Nhật ký',
          wideLabel: ' nhà trọ',
          icon: <LogsIcon />,
        },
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
