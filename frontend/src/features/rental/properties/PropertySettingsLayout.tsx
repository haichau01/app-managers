import { Outlet } from 'react-router'
import { PageHeading } from '../../../shared/PageHeading'
import { rentalPaths } from '../rentalPaths'
import { RentalTabs } from '../RentalTabs'
import { usePropertyScope } from './usePropertyScope'

/** PM16 Quản trị khu: cài đặt khu, phí dịch vụ, quỹ và tài khoản, nhật ký của khu. */
export function PropertySettingsLayout() {
  const scope = usePropertyScope()

  return (
    <>
      <PageHeading title="Quản trị khu" />
      <RentalTabs
        label="Mục quản trị khu"
        tabs={[
          { path: rentalPaths.propertySettings(scope.property.id), label: 'Cài đặt khu' },
          { path: rentalPaths.serviceFees(scope.property.id), label: 'Phí dịch vụ' },
          { path: rentalPaths.funds(scope.property.id), label: 'Quỹ, tài khoản' },
          { path: rentalPaths.propertyLogs(scope.property.id), label: 'Nhật ký khu' },
        ]}
      />
      <Outlet context={scope} />
    </>
  )
}
